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
        string? TaskType,
        string? TargetColumn,
        List<string>? FeatureColumns,
        string? DateColumn,
        string? Frequency,
        JsonElement? Horizon,
        string? Reasoning);

    // Returns the plan, or null with the reasons when the answer cannot be read at all. Correction says when the
    // task type was replaced because the target column's values only allow another one.
    public static (AnalysisPlan? Plan, List<string> Problems, string? Correction) Normalize(string json, DatasetProfile profile)
    {
        PlanResponse? response;
        try
        {
            response = JsonSerializer.Deserialize<PlanResponse>(StripCodeFence(json), Options);
        }
        catch (JsonException)
        {
            return (null, ["The answer was not valid JSON. Reply with the JSON object only."], null);
        }

        if (response is null || !Enum.TryParse<MlTaskType>(response.TaskType?.Trim(), ignoreCase: true, out var task))
            return (null, [$"taskType must be one of: {string.Join(", ", Enum.GetNames<MlTaskType>())}."], null);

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
            return (ForecastPlan(response, profile, target), [], null);

        var features = (response.FeatureColumns ?? [])
            .Select(f => MatchColumn(profile, f) ?? f.Trim())
            .Where(f => f != target)
            .Where(f => profile.Columns.FirstOrDefault(c => c.Name == f) is not { } column || AnalysisPlanRules.IsUsableFeature(column))
            .Distinct()
            .ToList();

        // An empty list means "use what fits"; the profile already knows which columns are usable.
        if (features.Count == 0)
            features = AnalysisPlanRules.SuggestFeatures(profile, target);

        return (new AnalysisPlan
        {
            TaskType = task,
            TargetColumn = target,
            FeatureColumns = features,
            Reasoning = response.Reasoning?.Trim()
        }, [], correction);
    }

    private static AnalysisPlan ForecastPlan(PlanResponse response, DatasetProfile profile, string target)
    {
        var dateColumn = MatchColumn(profile, response.DateColumn) ?? AnalysisPlanRules.SuggestDateColumn(profile)?.Name;
        var date = profile.Columns.FirstOrDefault(c => c.Name == dateColumn)?.Date;

        var frequency = Enum.TryParse<TimeFrequency>(response.Frequency?.Trim(), ignoreCase: true, out var f) && f != TimeFrequency.Irregular
            ? f
            : date is not null ? TimeSeriesRules.SuggestFrequency(date) : TimeFrequency.Monthly;

        return new AnalysisPlan
        {
            TaskType = MlTaskType.Forecasting,
            TargetColumn = target,
            DateColumn = dateColumn,
            Frequency = frequency,
            Aggregation = SeriesAggregation.Sum,
            Horizon = ReadHorizon(response.Horizon) ?? TimeSeriesRules.SuggestHorizon(frequency),
            Reasoning = response.Reasoning?.Trim()
        };
    }

    // Small models write horizons as 12, "12" or "12 months".
    private static int? ReadHorizon(JsonElement? horizon) => horizon switch
    {
        { ValueKind: JsonValueKind.Number } h when h.TryGetInt32(out var n) => n,
        { ValueKind: JsonValueKind.String } h when int.TryParse(new string(h.GetString()!.TakeWhile(char.IsDigit).ToArray()), out var n) => n,
        _ => null
    };

    private static string? MatchColumn(DatasetProfile profile, string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? null
            : profile.Columns.FirstOrDefault(c => string.Equals(c.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))?.Name;

    private static string StripCodeFence(string text)
    {
        var trimmed = text.Trim();
        if (!trimmed.StartsWith("```"))
            return trimmed;

        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');
        return start >= 0 && end > start ? trimmed[start..(end + 1)] : trimmed;
    }
}
