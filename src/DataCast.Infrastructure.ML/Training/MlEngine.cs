using System.Diagnostics;
using System.Globalization;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML;
using Microsoft.ML.AutoML;
using Microsoft.ML.Data;

namespace DataCast.Infrastructure.ML.Training;

// AutoML for classification and regression. The experiment only sees training rows; held-out test rows
// give the reported metrics, the baseline comparison and permutation feature importance.
internal sealed class MlEngine(IOptions<TrainingOptions> options, ILogger<MlEngine> logger) : IMlEngine
{
    private const int ImportanceRepeats = 2;
    private readonly TrainingOptions _options = options.Value;

    public Result<TrainedModel> Train(
        TabularData data,
        FileFormat format,
        DatasetProfile profile,
        AnalysisPlan plan,
        Action<int>? onModelTried = null,
        CancellationToken cancellationToken = default)
    {
        var table = TrainingTable.Create(data, format, profile, plan);
        var rows = data.Rows.Where(r => table.Label(r) is not null).ToList();
        if (rows.Count < AnalysisPlanRules.MinRows)
            return AnalysisErrors.NoUsableRows;

        var (train, test) = Split(rows);
        var ml = new MLContext(_options.Seed);
        var loader = ml.Data.CreateTextLoader(table.LoaderColumns(), separatorChar: '\t', hasHeader: true);
        IDataView Load(IEnumerable<string?[]> part) => loader.Load(new InMemoryTextSource(table.ToTsv(part)));

        var trainView = Load(train);
        var testView = Load(test);

        var stopwatch = Stopwatch.StartNew();
        Experiment experiment;
        try
        {
            experiment = RunExperiment(ml, plan.TaskType, trainView, table.ColumnInformation(), onModelTried, cancellationToken);
        }
        catch (Exception ex) when (ex.GetBaseException() is TimeoutException)
        {
            // AutoML throws when the time budget ends before the first model finishes.
            logger.LogWarning("AutoML finished no model within {Seconds}s", _options.MaxTrainingSeconds);
            return AnalysisErrors.TrainingTimedOut;
        }
        stopwatch.Stop();
        var (model, trainer, modelsTried, algorithms) = experiment;

        logger.LogInformation("AutoML picked {Trainer} after {Models} models in {Seconds:0.0}s", trainer, modelsTried, stopwatch.Elapsed.TotalSeconds);

        var importanceRows = test.Take(_options.MaxImportanceRows).ToList();
        var importance = PermutationImportance(table, model, importanceRows, Load, scored => PrimaryScore(ml, plan.TaskType, scored));

        var result = new TrainingResult
        {
            TaskType = plan.TaskType,
            BestTrainer = trainer,
            ModelsTried = modelsTried,
            TrainingSeconds = Math.Round(stopwatch.Elapsed.TotalSeconds, 1),
            TrainRows = train.Count,
            TestRows = test.Count,
            PositiveClass = table.PositiveClass,
            NegativeClass = table.NegativeClass,
            Metrics = Evaluate(ml, plan.TaskType, model.Transform(testView)),
            BaselineMetrics = Baseline(plan.TaskType, train.Select(r => table.Label(r)!).ToList(), test.Select(r => table.Label(r)!).ToList()),
            FeatureImportance = importance,
            Algorithms = algorithms,
            Unit = plan.TaskType == MlTaskType.Regression ? UnitRules.Detect(plan.TargetColumn, data.Title) : null,
            Source = data.Title
        };

        using var stream = new MemoryStream();
        ml.Model.Save(model, trainView.Schema, stream);
        return new TrainedModel(result, stream.ToArray());
    }

    private (List<string?[]> Train, List<string?[]> Test) Split(List<string?[]> rows)
    {
        var shuffled = rows.ToArray();
        new Random(_options.Seed).Shuffle(shuffled);

        var testCount = Math.Max(1, (int)Math.Round(shuffled.Length * _options.TestFraction));
        return (shuffled[testCount..].ToList(), shuffled[..testCount].ToList());
    }

    private Experiment RunExperiment(
        MLContext ml,
        MlTaskType task,
        IDataView train,
        ColumnInformation columns,
        Action<int>? onModelTried,
        CancellationToken cancellationToken)
    {
        var seconds = (uint)_options.MaxTrainingSeconds;
        return task switch
        {
            // AUC rather than accuracy: business targets such as churn are usually imbalanced.
            MlTaskType.BinaryClassification => Run(ml.Auto().CreateBinaryClassificationExperiment(new BinaryExperimentSettings
            {
                MaxExperimentTimeInSeconds = seconds,
                CancellationToken = cancellationToken,
                OptimizingMetric = BinaryClassificationMetric.AreaUnderRocCurve
            }), train, columns, onModelTried, "AreaUnderRocCurve", m => m.AreaUnderRocCurve),

            MlTaskType.MulticlassClassification => Run(ml.Auto().CreateMulticlassClassificationExperiment(new MulticlassExperimentSettings
            {
                MaxExperimentTimeInSeconds = seconds,
                CancellationToken = cancellationToken,
                OptimizingMetric = MulticlassClassificationMetric.MicroAccuracy
            }), train, columns, onModelTried, "MicroAccuracy", m => m.MicroAccuracy),

            MlTaskType.Regression => Run(ml.Auto().CreateRegressionExperiment(new RegressionExperimentSettings
            {
                MaxExperimentTimeInSeconds = seconds,
                CancellationToken = cancellationToken,
                OptimizingMetric = RegressionMetric.RSquared
            }), train, columns, onModelTried, "RSquared", m => m.RSquared),

            _ => throw new NotSupportedException($"Task type {task} is not trained by AutoML.")
        };
    }

    private static Experiment Run<TMetrics, TSettings>(
        ExperimentBase<TMetrics, TSettings> experiment,
        IDataView train,
        ColumnInformation columns,
        Action<int>? onModelTried,
        string metric,
        Func<TMetrics, double> score)
        where TMetrics : class
        where TSettings : ExperimentSettings
    {
        var tried = 0;
        var progress = new CallbackProgress<RunDetail<TMetrics>>(_ => onModelTried?.Invoke(Interlocked.Increment(ref tried)));
        var result = experiment.Execute(train, columns, preFeaturizer: null, progressHandler: progress);

        // The optimized metrics are all "higher is better" (AUC, micro accuracy, R squared).
        var algorithms = result.RunDetails
            .Where(r => r.ValidationMetrics is not null && double.IsFinite(score(r.ValidationMetrics)))
            .GroupBy(r => Algorithm(r.TrainerName))
            .Select(g => new AlgorithmTrial(g.Key, metric, Math.Round(g.Max(r => score(r.ValidationMetrics)), 4), g.Count(),
                Math.Round(g.Sum(r => r.RuntimeInSeconds), 1)))
            .OrderByDescending(a => a.Score)
            .ToList();

        return new Experiment(result.BestRun.Model, Algorithm(result.BestRun.TrainerName), Math.Max(tried, result.RunDetails.Count()), algorithms);
    }

    // AutoML names the whole pipeline ("ReplaceMissingValues=>...=>FastTreeBinary"); keep the algorithm. Multiclass
    // pipelines end with a key-to-value mapping that AutoML calls "Unknown".
    private static string Algorithm(string pipeline) =>
        pipeline.Split("=>").LastOrDefault(step => step != "Unknown") ?? pipeline;

    private sealed record Experiment(ITransformer Model, string Trainer, int ModelsTried, List<AlgorithmTrial> Algorithms);

    private static List<MetricValue> Evaluate(MLContext ml, MlTaskType task, IDataView scored)
    {
        var metrics = new List<MetricValue>();
        void Add(string name, double value)
        {
            if (double.IsFinite(value))
                metrics.Add(new MetricValue(name, Math.Round(value, 4)));
        }

        switch (task)
        {
            case MlTaskType.BinaryClassification:
                // Some trainers give scores without calibrated probabilities.
                var binary = scored.Schema.GetColumnOrNull("Probability") is not null
                    ? ml.BinaryClassification.Evaluate(scored, TrainingTable.LabelName)
                    : ml.BinaryClassification.EvaluateNonCalibrated(scored, TrainingTable.LabelName);
                Add("Accuracy", binary.Accuracy);
                Add("AreaUnderRocCurve", binary.AreaUnderRocCurve);
                Add("F1Score", binary.F1Score);
                Add("PositivePrecision", binary.PositivePrecision);
                Add("PositiveRecall", binary.PositiveRecall);
                break;

            case MlTaskType.MulticlassClassification:
                var multiclass = ml.MulticlassClassification.Evaluate(scored, TrainingTable.LabelName);
                Add("MicroAccuracy", multiclass.MicroAccuracy);
                Add("MacroAccuracy", multiclass.MacroAccuracy);
                Add("LogLoss", multiclass.LogLoss);
                break;

            default:
                var regression = ml.Regression.Evaluate(scored, TrainingTable.LabelName);
                Add("RSquared", regression.RSquared);
                Add("RootMeanSquaredError", regression.RootMeanSquaredError);
                Add("MeanAbsoluteError", regression.MeanAbsoluteError);
                break;
        }

        return metrics;
    }

    // The metric used for feature importance: AUC, micro accuracy or R².
    private static double PrimaryScore(MLContext ml, MlTaskType task, IDataView scored) => task switch
    {
        MlTaskType.BinaryClassification => ml.BinaryClassification.EvaluateNonCalibrated(scored, TrainingTable.LabelName).AreaUnderRocCurve,
        MlTaskType.MulticlassClassification => ml.MulticlassClassification.Evaluate(scored, TrainingTable.LabelName).MicroAccuracy,
        _ => ml.Regression.Evaluate(scored, TrainingTable.LabelName).RSquared
    };

    // Majority class for classification, the training mean for regression.
    private static List<MetricValue> Baseline(MlTaskType task, List<string> trainLabels, List<string> testLabels)
    {
        if (task != MlTaskType.Regression)
        {
            var majority = trainLabels.GroupBy(l => l).MaxBy(g => g.Count())!.Key;
            var accuracy = testLabels.Count(l => l == majority) / (double)testLabels.Count;
            var name = task == MlTaskType.BinaryClassification ? "Accuracy" : "MicroAccuracy";
            return [new MetricValue(name, Math.Round(accuracy, 4))];
        }

        var mean = trainLabels.Average(Parse);
        var actual = testLabels.Select(Parse).ToList();
        var testMean = actual.Average();
        var squaredError = actual.Sum(y => (y - mean) * (y - mean));
        var totalVariance = actual.Sum(y => (y - testMean) * (y - testMean));

        return
        [
            new MetricValue("RSquared", Math.Round(totalVariance == 0 ? 0 : 1 - squaredError / totalVariance, 4)),
            new MetricValue("RootMeanSquaredError", Math.Round(Math.Sqrt(squaredError / actual.Count), 4)),
            new MetricValue("MeanAbsoluteError", Math.Round(actual.Average(y => Math.Abs(y - mean)), 4))
        ];

        static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    }

    // Shuffles one original column at a time in the test rows and measures how much the score drops.
    private List<FeatureImportance> PermutationImportance(
        TrainingTable table,
        ITransformer model,
        List<string?[]> rows,
        Func<IEnumerable<string?[]>, IDataView> load,
        Func<IDataView, double> score)
    {
        if (rows.Count < 2)
            return [];

        var baseline = score(model.Transform(load(rows)));
        var random = new Random(_options.Seed);
        var drops = new List<(string Column, double Drop)>();

        foreach (var feature in table.Features)
        {
            var total = 0.0;
            for (var repeat = 0; repeat < ImportanceRepeats; repeat++)
            {
                var order = Enumerable.Range(0, rows.Count).ToArray();
                random.Shuffle(order);

                var shuffled = rows.Select((row, i) =>
                {
                    var copy = (string?[])row.Clone();
                    copy[feature.SourceIndex] = rows[order[i]][feature.SourceIndex];
                    return copy;
                }).ToList();

                total += baseline - score(model.Transform(load(shuffled)));
            }

            var drop = total / ImportanceRepeats;
            drops.Add((feature.Column, double.IsFinite(drop) ? Math.Max(0, drop) : 0));
        }

        var sum = drops.Sum(d => d.Drop);
        return drops
            .Select(d => new FeatureImportance(d.Column, sum > 0 ? Math.Round(d.Drop / sum, 4) : 0))
            .OrderByDescending(d => d.Importance)
            .ToList();
    }

    // Reports synchronously; Progress<T> would post to a thread-pool context.
    private sealed class CallbackProgress<T>(Action<T> callback) : IProgress<T>
    {
        public void Report(T value) => callback(value);
    }
}
