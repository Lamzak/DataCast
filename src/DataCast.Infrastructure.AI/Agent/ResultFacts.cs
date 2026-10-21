using System.Globalization;
using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;

namespace DataCast.Infrastructure.AI.Agent;

// The only numbers the writer may use: computed by ML.NET, formatted here, never calculated by the LLM.
internal static class ResultFacts
{
    private const int TopFactors = 5;
    private const int ForecastPeriodsShown = 3;
    private const int MaxPeriodsListed = 24;

    public static string Format(string question, AnalysisPlan plan, TrainingResult result)
    {
        var facts = new StringBuilder()
            .AppendLine($"Question: {question}");
        if (result.Source is not null)
            facts.AppendLine($"The data file's title: {result.Source}");
        if (result.Unit is not null)
            facts.AppendLine($"Values of \"{plan.TargetColumn}\" are in {result.Unit}.");

        if (result.Description is { } description)
            AppendDescription(facts, plan, result, description);
        else if (result.Forecast is { } forecast)
            AppendForecast(facts, plan, result, forecast);
        else
            AppendPrediction(facts, plan, result);

        return facts.ToString();
    }

    private static void AppendPrediction(StringBuilder facts, AnalysisPlan plan, TrainingResult result)
    {
        facts.AppendLine(result.TaskType switch
        {
            MlTaskType.BinaryClassification => $"Predicted: whether \"{plan.TargetColumn}\" is \"{result.PositiveClass}\" (yes or no).",
            MlTaskType.MulticlassClassification => $"Predicted: the category in \"{plan.TargetColumn}\".",
            _ => $"Predicted: the amount in \"{plan.TargetColumn}\"."
        });

        foreach (var metric in result.Metrics)
        {
            var baseline = result.BaselineMetrics.FirstOrDefault(b => b.Name == metric.Name);
            facts.AppendLine($"{Label(metric.Name)}: {Value(metric)}" +
                             (baseline is null ? string.Empty : $" (simple baseline without ML: {Value(baseline)})"));
        }

        if (result.FeatureImportance.Count > 0)
            facts.AppendLine("Most important factors: " + string.Join(", ",
                result.FeatureImportance.Take(TopFactors).Select(f => $"\"{f.Column}\" {Percent(f.Importance)}")));

        facts.AppendLine($"Tested on {result.TestRows} rows the model had not seen.");
    }

    private static void AppendForecast(StringBuilder facts, AnalysisPlan plan, TrainingResult result, ForecastOutput forecast)
    {
        facts.AppendLine($"Forecast: \"{plan.TargetColumn}\", {forecast.Frequency.ToString().ToLowerInvariant()} periods, " +
                         $"{forecast.Forecast.Count} periods ahead, from {forecast.History.Count} periods of history.");
        facts.AppendLine(result.BestTrainer == TimeSeriesRules.SeasonalNaiveMethod
            ? "Method: repeating the same period of the previous season, because it was more accurate than the SSA model on the validation periods."
            : "Method: SSA (singular spectrum analysis), which learns the trend and seasonal cycles of the history.");

        foreach (var metric in result.Metrics)
        {
            var baseline = result.BaselineMetrics.FirstOrDefault(b => b.Name == metric.Name);
            facts.AppendLine($"{Label(metric.Name)} on the last {result.TestRows} held-out periods: {Value(metric)}" +
                             (baseline is null ? string.Empty : $" (seasonal baseline, same period one season earlier: {Value(baseline)})"));
        }

        // Every period for up to two years ahead, so questions like "the top 3 months of 2027" can be answered;
        // longer horizons only the first periods and the last.
        var shown = forecast.Forecast.Count <= MaxPeriodsListed
            ? forecast.Forecast
            : forecast.Forecast.Take(ForecastPeriodsShown).Append(forecast.Forecast[^1]).Distinct();
        foreach (var point in shown)
        {
            facts.AppendLine($"Forecast for {Period(point.Period, forecast.Frequency, plan.Language)}: {Number(point.Value)} " +
                             $"(likely range {Number(point.Lower)} to {Number(point.Upper)}).");
        }

        // Ranked here, not by the model: given only the dates in order, gemma4:31b named the wrong third-highest month.
        var ranked = forecast.Forecast.OrderByDescending(p => p.Value).Take(MaxPeriodsListed).ToList();
        facts.AppendLine("Forecast periods from highest to lowest: " +
                         string.Join(", ", ranked.Select((p, i) => $"{i + 1}. {Period(p.Period, forecast.Frequency, plan.Language)} ({Number(p.Value)})")) + ".");
        facts.AppendLine($"Highest forecast: {Period(ranked[0].Period, forecast.Frequency, plan.Language)} with {Number(ranked[0].Value)}. " +
                         $"Lowest forecast: {Period(forecast.Forecast.MinBy(p => p.Value)!.Period, forecast.Frequency, plan.Language)} with {Number(forecast.Forecast.Min(p => p.Value))}.");

        AppendHighlights(facts, plan, result, h => Period(h.Period!.Value, forecast.Frequency, plan.Language), h => Number(h.Value),
            d => Period(d, forecast.Frequency, plan.Language));
    }

    // The periods or groups the question singles out, picked in C#; the chart marks the same ones.
    private static void AppendHighlights(StringBuilder facts, AnalysisPlan plan, TrainingResult result,
        Func<HighlightedValue, string> name, Func<HighlightedValue, string> value, Func<DateTime, string> period)
    {
        var highlighted = AnalysisHighlights.Of(plan, result);
        if (highlighted.Count == 0)
            return;

        var which = plan.Highlight == Extreme.Highest ? "highest" : "lowest";
        var window = (plan.HighlightFrom, plan.HighlightTo) switch
        {
            ({ } from, { } to) => $" from {period(from)} to {period(to)}",
            ({ } from, null) => $" from {period(from)}",
            (null, { } to) => $" up to {period(to)}",
            _ => string.Empty
        };
        facts.AppendLine($"Answer to the question (the {which} {highlighted.Count}{window}): " +
                         string.Join(", ", highlighted.Select(h => $"{name(h)} ({value(h)})")) + ". These are marked on the chart.");
    }

    // Periods in words ("janar 2026", "January 2026") so the writer copies a readable name instead of a date.
    private static string Period(DateTime period, TimeFrequency? frequency, string language) => frequency switch
    {
        TimeFrequency.Yearly => period.Year.ToString(CultureInfo.InvariantCulture),
        TimeFrequency.Quarterly => $"Q{(period.Month - 1) / 3 + 1} {period.Year}",
        TimeFrequency.Monthly => period.ToString("MMMM yyyy", CultureInfo.GetCultureInfo(language == "sq" ? "sq-AL" : "en-US")),
        _ => period.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    };

    // Everything a "what happened" question needs, ranked here so the writer never sorts or compares numbers itself.
    private static void AppendDescription(StringBuilder facts, AnalysisPlan plan, TrainingResult result, DescriptionOutput description)
    {
        var column = $"\"{plan.TargetColumn}\"";
        var per = description.DateColumn is not null
            ? $"per {description.Frequency?.ToString().ToLowerInvariant()} period"
            : description.GroupBy is { } group ? $"per value of \"{group}\"" : "overall";
        facts.AppendLine(description.Measure switch
        {
            DescriptionMeasure.Sum => $"Measure: total of {column} {per}.",
            DescriptionMeasure.Mean => $"Measure: average of {column} {per}.",
            DescriptionMeasure.Count => $"Measure: how many rows have each value of {column}.",
            _ => $"Measure: share of rows where {column} is \"{description.FocusValue}\", {per}."
        });
        facts.AppendLine($"Rows used: {description.RowsUsed}.");

        if (description.Statistics is { } s)
        {
            facts.AppendLine($"Whole column: {s.Count} values, total {Number(s.Sum)}, average {Number(s.Mean)}, median {Number(s.Median)}, " +
                             $"lowest {Number(s.Min)}, highest {Number(s.Max)}.");
        }

        string Value(DescribedValue v) => description.Measure switch
        {
            DescriptionMeasure.Share => Percent(v.Value),
            DescriptionMeasure.Count => $"{Number(v.Value)} rows ({Percent(v.Value / description.RowsUsed)})",
            _ => Number(v.Value)
        };

        string Name(string label, DateTime? period) =>
            period is { } p && description.DateColumn is not null ? Period(p, description.Frequency, plan.Language) : label;

        AppendHighlights(facts, plan, result, h => Name(h.Label, h.Period), h => Value(new DescribedValue(h.Label, h.Value, 0, h.Period)),
            d => Period(d, description.Frequency, plan.Language));

        var ranked = description.Values.OrderByDescending(v => v.Value).ToList();
        if (ranked.Count > 0)
        {
            facts.AppendLine($"From highest to lowest ({ranked.Count} in total): " +
                             string.Join(", ", ranked.Take(MaxPeriodsListed).Select((v, i) => $"{i + 1}. {Name(v.Label, v.Period)} ({Value(v)})")) + ".");
            if (ranked.Count > MaxPeriodsListed)
            {
                facts.AppendLine("The lowest ones, from lowest up: " +
                                 string.Join(", ", ranked.AsEnumerable().Reverse().Take(ForecastPeriodsShown + 2).Select(v => $"{Name(v.Label, v.Period)} ({Value(v)})")) + ".");
            }
        }

        if (description.Years.Count > 1)
        {
            facts.AppendLine("Per year: " + string.Join(", ", description.Years.Select(y => $"{y.Label} {Number(y.Value)} ({y.Rows} periods)")) + ".");
            var full = description.Years.Where(y => y.Rows == description.Years.Max(x => x.Rows)).ToList();
            if (full.Count > 1)
            {
                var change = (full[^1].Value - full[0].Value) / Math.Abs(full[0].Value);
                facts.AppendLine($"Change from {full[0].Label} to {full[^1].Label} (complete years only): {Percent(change)}.");
            }
        }
    }

    private static string Label(string metric) => metric switch
    {
        "Accuracy" or "MicroAccuracy" => "Accuracy",
        "MacroAccuracy" => "Average accuracy per category",
        "AreaUnderRocCurve" => "AUC (0.5 = chance, 1 = perfect)",
        "F1Score" => "F1",
        "PositivePrecision" => "Precision (of the cases predicted yes, how many were right)",
        "PositiveRecall" => "Recall (of the real yes cases, how many were found)",
        "RSquared" => "R squared (share of variation explained, 1 = all)",
        "MeanAbsoluteError" => "Average error",
        "RootMeanSquaredError" => "Typical error (RMSE)",
        "MeanAbsolutePercentageError" => "Average percentage error (MAPE)",
        _ => metric
    };

    private static string Value(MetricValue metric) => metric.Name switch
    {
        "Accuracy" or "MicroAccuracy" or "MacroAccuracy" or "F1Score" or "PositivePrecision" or "PositiveRecall"
            or "MeanAbsolutePercentageError" => Percent(metric.Value),
        "AreaUnderRocCurve" or "RSquared" or "LogLoss" => metric.Value.ToString("0.00", CultureInfo.InvariantCulture),
        _ => Number(metric.Value)
    };

    private static string Percent(double ratio) => (ratio * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    private static string Number(double value) =>
        value.ToString(Math.Abs(value) >= 100 ? "0" : "0.##", CultureInfo.InvariantCulture);
}
