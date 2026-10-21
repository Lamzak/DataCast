using System.Globalization;
using System.Text.Json;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;

namespace DataCast.Infrastructure.AI.Agent;

// Turns the planner's JSON into an AnalysisPlan. Deterministic fixes only (exact column names, the task type the
// target column allows, defaults the profile already decides, no identifiers as features); anything else is left
// for the validator to reject.
internal static class PlanNormalizer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    private sealed record PlanResponse(
        bool? Answerable,
        string? Reason,
        string? TaskType,
        string? TargetColumn,
        List<string>? FeatureColumns,
        string? DateColumn,
        string? Frequency,
        JsonElement? Horizon,
        string? GroupBy,
        string? Aggregation,
        string? Highlight,
        JsonElement? HighlightCount,
        string? HighlightFrom,
        string? HighlightTo,
        string? Reasoning);

    // Plan: null with Problems when the answer cannot be read, or with Unanswerable (the model's reason) when the data
    // cannot answer the question. Correction: the task type was replaced because the target column only allows another.
    internal sealed record Normalized(AnalysisPlan? Plan, List<string> Problems, string? Correction = null, string? Unanswerable = null);

    public static Normalized Normalize(string json, DatasetProfile profile)
    {
        PlanResponse? response;
        try
        {
            response = JsonSerializer.Deserialize<PlanResponse>(JsonReply.Unwrap(json), Options);
        }
        catch (JsonException)
        {
            return new(null, ["The answer was not valid JSON. Reply with the JSON object only."]);
        }

        if (response is { Answerable: false })
            return new(null, [], Unanswerable: string.IsNullOrWhiteSpace(response.Reason) ? "-" : response.Reason.Trim());

        if (response is null || !Enum.TryParse<MlTaskType>(response.TaskType?.Trim(), ignoreCase: true, out var task))
            return new(null, [$"taskType must be one of: {string.Join(", ", Enum.GetNames<MlTaskType>())}."]);

        var target = MatchColumn(profile, response.TargetColumn) ?? response.TargetColumn?.Trim() ?? string.Empty;

        // Small models mislabel the task (e.g. regression or a forecast on a yes/no column); then the column decides it.
        string? correction = null;
        if (profile.Columns.FirstOrDefault(c => c.Name == target) is { } column
            && !AnalysisPlanRules.TaskFits(task, column)
            && AnalysisPlanRules.SuggestTaskType(column) is { } fitting)
        {
            correction = $"task type {task} changed to {fitting} for '{target}'";
            task = fitting;
        }

        if (task == MlTaskType.Forecasting)
            return new(ForecastPlan(response, profile, target), []);

        if (task == MlTaskType.Description)
            return new(DescriptionPlan(response, profile, target), [], correction);

        var features = (response.FeatureColumns ?? [])
            .Select(f => MatchColumn(profile, f) ?? f.Trim())
            .Where(f => f != target)
            .Where(f => profile.Columns.FirstOrDefault(c => c.Name == f) is not { } column || AnalysisPlanRules.IsUsableFeature(column))
            .Distinct()
            .ToList();

        // An empty list means "use what fits"; the profile already knows which columns are usable.
        if (features.Count == 0)
            features = AnalysisPlanRules.SuggestFeatures(profile, target);

        // Nothing to learn from but the date: an amount over time is a forecast, not a regression on the date.
        if (features.Count == 0 && task == MlTaskType.Regression && AnalysisPlanRules.SuggestDateColumn(profile) is not null)
            return new(ForecastPlan(response, profile, target), [], $"task type {task} changed to Forecasting for '{target}': no inputs besides the date");

        return new(new AnalysisPlan
        {
            TaskType = task,
            TargetColumn = target,
            FeatureColumns = features,
            Reasoning = response.Reasoning?.Trim()
        }, [], correction);
    }

    // A breakdown by period wins over one by group; with neither, the whole column is described.
    private static AnalysisPlan DescriptionPlan(PlanResponse response, DatasetProfile profile, string target)
    {
        var dateColumn = MatchColumn(profile, response.DateColumn);
        var date = profile.Columns.FirstOrDefault(c => c.Name == dateColumn)?.Date;
        var frequency = Enum.TryParse<TimeFrequency>(response.Frequency?.Trim(), ignoreCase: true, out var f) && f != TimeFrequency.Irregular
            ? f
            : date is not null ? TimeSeriesRules.SuggestFrequency(date) : (TimeFrequency?)null;

        var plan = new AnalysisPlan
        {
            TaskType = MlTaskType.Description,
            TargetColumn = target,
            DateColumn = dateColumn,
            Frequency = dateColumn is null ? null : frequency,
            GroupBy = dateColumn is null ? GroupColumn(profile, response.GroupBy, target) : null,
            Aggregation = ReadAggregation(response.Aggregation),
            Reasoning = response.Reasoning?.Trim()
        };
        return WithHighlight(plan, response);
    }

    // Grouping the target by itself means no grouping (models sometimes repeat the target there).
    private static string? GroupColumn(DatasetProfile profile, string? groupBy, string target)
    {
        var column = MatchColumn(profile, groupBy) ?? NullIfEmpty(groupBy);
        return column == target ? null : column;
    }

    private static SeriesAggregation ReadAggregation(string? value) =>
        Enum.TryParse<SeriesAggregation>(value?.Trim(), ignoreCase: true, out var aggregation) ? aggregation : SeriesAggregation.Sum;

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Equals("null", StringComparison.OrdinalIgnoreCase) ? null : value.Trim();

    private static AnalysisPlan ForecastPlan(PlanResponse response, DatasetProfile profile, string target)
    {
        var dateColumn = MatchColumn(profile, response.DateColumn) ?? AnalysisPlanRules.SuggestDateColumn(profile)?.Name;
        var date = profile.Columns.FirstOrDefault(c => c.Name == dateColumn)?.Date;

        var frequency = Enum.TryParse<TimeFrequency>(response.Frequency?.Trim(), ignoreCase: true, out var f) && f != TimeFrequency.Irregular
            ? f
            : date is not null ? TimeSeriesRules.SuggestFrequency(date) : TimeFrequency.Monthly;

        var plan = WithHighlight(new AnalysisPlan
        {
            TaskType = MlTaskType.Forecasting,
            TargetColumn = target,
            DateColumn = dateColumn,
            Frequency = frequency,
            Aggregation = ReadAggregation(response.Aggregation),
            Horizon = ReadHorizon(response.Horizon) ?? TimeSeriesRules.SuggestHorizon(frequency),
            Reasoning = response.Reasoning?.Trim()
        }, response);

        // The forecast has to reach the period the question asks about, or there is nothing in it to mark.
        if (plan.HighlightTo is { } to && date is not null && to > date.Max)
        {
            var needed = TimeSeriesRules.PeriodCount(date.Max, to, frequency) - 1;
            plan = plan with { Horizon = Math.Min(Math.Max(plan.Horizon ?? 0, needed), TimeSeriesRules.MaxHorizon) };
        }
        return plan;
    }

    // Marks only what the question singles out: one to three periods or groups. Larger counts are ranges, not marked.
    private static AnalysisPlan WithHighlight(AnalysisPlan plan, PlanResponse response)
    {
        if (!Enum.TryParse<Extreme>(response.Highlight?.Trim(), ignoreCase: true, out var extreme) || !AnalysisHighlights.Supports(plan))
            return plan;

        var count = ReadHorizon(response.HighlightCount) ?? 1;
        if (count is < 1 or > AnalysisHighlights.MaxCount)
            return plan;

        var (from, to) = (ReadDate(response.HighlightFrom, end: false), ReadDate(response.HighlightTo, end: true));
        if (from > to)
            (from, to) = (null, null);
        return plan with { Highlight = extreme, HighlightCount = count, HighlightFrom = from, HighlightTo = to };
    }

    // "2027" is the whole year and "2027-03" the whole month; end picks their last day instead of the first.
    private static DateTime? ReadDate(string? value, bool end)
    {
        var text = NullIfEmpty(value);
        if (text is null)
            return null;

        if (text.Length == 4 && int.TryParse(text, out var year) && year is > 1900 and < 2200)
            return end ? new DateTime(year, 12, 31) : new DateTime(year, 1, 1);

        if (DateTime.TryParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
            return end ? month.AddMonths(1).AddDays(-1) : month;

        return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;
    }

    // Small models write counts as 12, "12" or "12 months".
    private static int? ReadHorizon(JsonElement? horizon) => horizon switch
    {
        { ValueKind: JsonValueKind.Number } h when h.TryGetInt32(out var n) => n,
        { ValueKind: JsonValueKind.String } h when int.TryParse(new string(h.GetString()!.TakeWhile(char.IsDigit).ToArray()), out var n) => n,
        _ => null
    };

    // The profile shows column names in quotes, and models sometimes copy the quotes along with the name.
    private static string? MatchColumn(DatasetProfile profile, string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? null
            : profile.Columns.FirstOrDefault(c => string.Equals(c.Name, name.Trim().Trim(Quotes), StringComparison.OrdinalIgnoreCase))?.Name;

    private static readonly char[] Quotes = ['"', '\'', '`', '“', '”', '„', '«', '»'];
}
