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

    public static string Format(string question, AnalysisPlan plan, TrainingResult result)
    {
        var facts = new StringBuilder()
            .AppendLine($"Question: {question}");

        if (result.Forecast is { } forecast)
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

        foreach (var point in forecast.Forecast.Take(ForecastPeriodsShown).Append(forecast.Forecast[^1]).Distinct())
        {
            facts.AppendLine($"Forecast for {point.Period:yyyy-MM-dd}: {Number(point.Value)} " +
                             $"(likely range {Number(point.Lower)} to {Number(point.Upper)}).");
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
