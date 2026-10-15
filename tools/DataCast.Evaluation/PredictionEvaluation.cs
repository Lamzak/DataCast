using System.Globalization;
using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.ML.Training;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.Evaluation;

// Research question, part (a): how good are the AutoML models DataCast trains, compared with a naive baseline
// (majority class, or the training mean)? Writes docs/evaluation/prediction.md.
internal static class PredictionEvaluation
{
    private const MlTaskType Binary = MlTaskType.BinaryClassification;
    private const MlTaskType Multiclass = MlTaskType.MulticlassClassification;
    private const MlTaskType Regression = MlTaskType.Regression;

    private sealed record PredictionCase(string Name, string File, MlTaskType Task, string Target, string[]? Exclude = null);

    private static readonly PredictionCase[] Cases =
    [
        new("Telco churn", "classification/telco-customer-churn.csv", Binary, "Churn"),
        // The dataset's documentation: call duration is only known after the call, so it leaks the answer.
        new("Bank marketing", "classification/bank-marketing.csv", Binary, "y", ["duration"]),
        new("Credit card default", "classification/credit-card-default.xls", Binary, "default payment next month"),
        new("Telco payment method", "classification/telco-customer-churn.csv", Multiclass, "PaymentMethod"),
        new("California housing: ocean proximity", "regression/california-housing.csv", Multiclass, "ocean_proximity"),
        new("Wine quality (as category)", "regression/wine-quality-red.csv", Multiclass, "quality"),
        new("California housing: house value", "regression/california-housing.csv", Regression, "median_house_value"),
        new("Wine quality (as score)", "regression/wine-quality-red.csv", Regression, "quality"),
        new("Concrete strength", "regression/concrete-strength.xls", Regression, "Concrete compressive strength(MPa, megapascals)"),
        new("Energy efficiency: heating load", "regression/energy-efficiency.xlsx", Regression, "Y1", ["Y2"])
    ];

    public static async Task RunAsync(EvaluationContext context, int seconds)
    {
        var engine = new MlEngine(Options.Create(new TrainingOptions { MaxTrainingSeconds = seconds }), NullLogger<MlEngine>.Instance);
        var classification = new List<string>();
        var regression = new List<string>();
        var leaderboards = new List<(string Case, IReadOnlyList<AlgorithmTrial> Algorithms)>();
        int run = 0, beatBaseline = 0;

        foreach (var testCase in Cases)
        {
            if (!context.SampleExists(testCase.File))
            {
                Console.WriteLine($"Skipped {testCase.Name}: {testCase.File} not downloaded.");
                continue;
            }

            var (data, format, profile) = await context.LoadAsync(testCase.File);
            var target = profile.Columns.Single(c => c.Name.Trim() == testCase.Target.Trim()).Name;
            var plan = new AnalysisPlan
            {
                TaskType = testCase.Task,
                TargetColumn = target,
                FeatureColumns = AnalysisPlanRules.SuggestFeatures(profile, target).Except(testCase.Exclude ?? []).ToList()
            };

            var trained = engine.Train(data, format, profile, plan);
            if (trained.IsFailure)
            {
                Console.WriteLine($"Failed {testCase.Name}: {trained.FirstError!.Code}");
                continue;
            }

            var result = trained.Value.Result;
            var factors = string.Join(", ", result.FeatureImportance.Take(3).Select(f => $"{f.Column} {Percent(f.Importance)}"));
            leaderboards.Add((testCase.Name, result.Algorithms));
            run++;

            if (testCase.Task == Regression)
            {
                var r2 = Metric(result.Metrics, "RSquared");
                var mae = Metric(result.Metrics, "MeanAbsoluteError");
                var baselineMae = Metric(result.BaselineMetrics, "MeanAbsoluteError");
                if (mae < baselineMae) beatBaseline++;

                regression.Add($"| {testCase.Name} | {result.TrainRows + result.TestRows:N0} | {plan.FeatureColumns.Count} | {result.BestTrainer} " +
                               $"| {Fixed(r2)} | {Number(mae)} | {Number(baselineMae)} | {Percent(1 - mae / baselineMae)} | {factors} |");
                Console.WriteLine($"{testCase.Name}: R² {Fixed(r2)}, MAE {Number(mae)} vs baseline {Number(baselineMae)}");
            }
            else
            {
                var accuracyName = testCase.Task == Binary ? "Accuracy" : "MicroAccuracy";
                var accuracy = Metric(result.Metrics, accuracyName);
                var baseline = Metric(result.BaselineMetrics, accuracyName);
                var extra = testCase.Task == Binary
                    ? $"AUC {Fixed(Metric(result.Metrics, "AreaUnderRocCurve"))}, F1 {Percent(Metric(result.Metrics, "F1Score"))}"
                    : $"macro accuracy {Percent(Metric(result.Metrics, "MacroAccuracy"))}";
                if (accuracy > baseline) beatBaseline++;

                classification.Add($"| {testCase.Name} | {(testCase.Task == Binary ? "Yes/no" : "Category")} | {result.TrainRows + result.TestRows:N0} " +
                                   $"| {plan.FeatureColumns.Count} | {result.BestTrainer} | {Percent(accuracy)} | {Percent(baseline)} | {extra} | {factors} |");
                Console.WriteLine($"{testCase.Name}: accuracy {Percent(accuracy)} vs baseline {Percent(baseline)}");
            }
        }

        var report = new StringBuilder()
            .AppendLine("# Prediction evaluation: AutoML vs naive baseline")
            .AppendLine()
            .AppendLine($"Generated {DateTime.Now:yyyy-MM-dd} by `tools/DataCast.Evaluation prediction` with a {seconds} s AutoML budget per case, on CPU.")
            .AppendLine("Each case uses the same pipeline as the app: the profile picks the features (identifiers, constant and mostly")
            .AppendLine("empty columns removed), AutoML trains on 80% of the rows, and every number below is measured on the other 20%.")
            .AppendLine("The baseline is the most common class (classification) or the training mean (regression). Top factors are")
            .AppendLine("permutation importance on the test rows.")
            .AppendLine()
            .AppendLine($"The model beats the baseline on {beatBaseline} of {run} cases.")
            .AppendLine()
            .AppendLine("## Classification")
            .AppendLine()
            .AppendLine("| Case | Type | Rows | Features | Best model | Accuracy | Baseline | Other | Top factors |")
            .AppendLine("|---|---|---|---|---|---|---|---|---|");
        classification.ForEach(r => report.AppendLine(r));
        report.AppendLine()
            .AppendLine("## Regression")
            .AppendLine()
            .AppendLine("| Case | Rows | Features | Best model | R² | MAE | Baseline MAE | Error reduction | Top factors |")
            .AppendLine("|---|---|---|---|---|---|---|---|---|");
        regression.ForEach(r => report.AppendLine(r));
        report.AppendLine()
            .AppendLine("Bank marketing leaves out `duration` (known only after the call); energy efficiency leaves out `Y2` (the cooling")
            .AppendLine("load, a second target).");

        AppendAlgorithms(report, leaderboards);

        Console.WriteLine($"Wrote {context.WriteReport("prediction.md", report.ToString())}");
    }

    // Every algorithm AutoML tried per case, and how often each one won: evidence for letting AutoML choose.
    private static void AppendAlgorithms(StringBuilder report, List<(string Case, IReadOnlyList<AlgorithmTrial> Algorithms)> leaderboards)
    {
        report.AppendLine()
            .AppendLine("## Algorithms compared")
            .AppendLine()
            .AppendLine("AutoML's validation score per algorithm, best first, with the number of runs (different settings) in brackets.")
            .AppendLine("Validation data is part of the training rows, so these scores are not the test results above. AUC for yes/no,")
            .AppendLine("micro accuracy for categories, R² for amounts. A negative R² means worse than always predicting the average,")
            .AppendLine("which happens when an algorithm only got one or two early settings before the time budget ran out.")
            .AppendLine()
            .AppendLine("| Case | Algorithms tried | Best - worst |")
            .AppendLine("|---|---|---|");
        foreach (var (name, algorithms) in leaderboards.Where(l => l.Algorithms.Count > 0))
        {
            var tried = string.Join(", ", algorithms.Select(a => $"{a.Algorithm} {Score(a)} ({a.Runs})"));
            var spread = algorithms.Count > 1 ? Fixed(algorithms[0].Score - algorithms[^1].Score) : "-";
            report.AppendLine($"| {name} | {tried} | {spread} |");
        }

        var wins = leaderboards.Where(l => l.Algorithms.Count > 0)
            .GroupBy(l => Family(l.Algorithms[0].Algorithm))
            .OrderByDescending(g => g.Count())
            .Select(g => $"{g.Key} {g.Count()}");
        report.AppendLine()
            .AppendLine($"Winning algorithm family per case: {string.Join(", ", wins)}. No single algorithm wins every case, which is")
            .AppendLine("why DataCast lets AutoML compare them on each dataset instead of fixing one.");
    }

    // "FastTreeBinary", "FastTreeOva", "FastTreeRegression" are one family: FastTree.
    private static string Family(string algorithm) =>
        new[] { "Binary", "Ova", "Regression", "Multi", "MaximumEntropy", "Tweedie" }
            .Aggregate(algorithm, (name, suffix) => name.EndsWith(suffix) && name.Length > suffix.Length ? name[..^suffix.Length] : name);

    private static string Score(AlgorithmTrial algorithm) =>
        algorithm.Metric == "MicroAccuracy" ? Percent(algorithm.Score) : Fixed(algorithm.Score);

    private static double Metric(IEnumerable<MetricValue> metrics, string name) => metrics.Single(m => m.Name == name).Value;

    private static string Percent(double value) => (value * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string Fixed(double value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Number(double value) => value.ToString(Math.Abs(value) >= 100 ? "N0" : "0.##", CultureInfo.InvariantCulture);
}
