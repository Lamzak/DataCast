using DataCast.Application.Common.Models;

namespace DataCast.Web.Common;

// How each metric key from TrainingResult is shown.
public static class MetricFormatter
{
    private static readonly HashSet<string> Ratios =
    [
        "Accuracy", "F1Score", "PositivePrecision", "PositiveRecall", "MicroAccuracy", "MacroAccuracy",
        "MeanAbsolutePercentageError"
    ];

    private static readonly HashSet<string> LowerIsBetter =
        ["LogLoss", "RootMeanSquaredError", "MeanAbsoluteError", "MeanAbsolutePercentageError"];

    // The metrics shown as headline cards, in order.
    public static readonly Dictionary<string, string[]> Headline = new()
    {
        ["BinaryClassification"] = ["Accuracy", "AreaUnderRocCurve", "F1Score", "PositiveRecall"],
        ["MulticlassClassification"] = ["MicroAccuracy", "MacroAccuracy", "LogLoss"],
        ["Regression"] = ["RSquared", "MeanAbsoluteError", "RootMeanSquaredError"],
        ["Forecasting"] = ["MeanAbsolutePercentageError", "MeanAbsoluteError", "RootMeanSquaredError"]
    };

    public static string Format(string name, double value) =>
        Ratios.Contains(name) ? value.ToString("P1")
        : name is "AreaUnderRocCurve" or "RSquared" or "LogLoss" ? value.ToString("0.00")
        : Formatters.Number(value);

    public static bool IsBetter(string name, double model, double baseline) =>
        LowerIsBetter.Contains(name) ? model < baseline : model > baseline;

    public static IEnumerable<string> HeadlineFor(TrainingResult result) =>
        Headline.TryGetValue(result.TaskType.ToString(), out var names) ? names : result.Metrics.Select(m => m.Name);

    public static double? Find(IEnumerable<MetricValue> metrics, string name) =>
        metrics.FirstOrDefault(m => m.Name == name)?.Value;
}