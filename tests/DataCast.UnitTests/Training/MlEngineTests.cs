using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.Files;
using DataCast.Infrastructure.ML.Profiling;
using DataCast.Infrastructure.ML.Training;
using DataCast.Infrastructure.Storage;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.UnitTests.Training;

// End-to-end AutoML runs on the real sample files with a short time budget (about 10 s each).
// Skipped when the samples have not been downloaded.
public class MlEngineTests
{
    private static readonly string SamplesRoot = Path.Combine(TestPaths.RepositoryRoot, "data", "samples");

    private readonly TabularFileReader _reader;
    private readonly DatasetProfiler _profiler = new();
    private readonly MlEngine _engine = new(
        Options.Create(new TrainingOptions { MaxTrainingSeconds = 10 }),
        NullLogger<MlEngine>.Instance);

    public MlEngineTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = SamplesRoot }), new TestHostEnvironment());
        _reader = new TabularFileReader(storage, NullLogger<TabularFileReader>.Instance);
    }

    [Fact]
    public async Task Predicts_telco_churn()
    {
        var result = await TrainAsync("classification/telco-customer-churn.csv", MlTaskType.BinaryClassification, "Churn");

        Assert.Equal("Yes", result.PositiveClass);
        Assert.InRange(Metric(result.Metrics, "AreaUnderRocCurve"), 0.75, 1);
        Assert.True(Metric(result.Metrics, "Accuracy") > Metric(result.BaselineMetrics, "Accuracy"));
        Assert.DoesNotContain(result.FeatureImportance, f => f.Column == "customerID");
        Assert.Equal(1, result.FeatureImportance.Sum(f => f.Importance), 2);
        Assert.Contains(result.FeatureImportance.Take(5), f => f.Column is "Contract" or "tenure" or "TotalCharges" or "InternetService");
    }

    [Fact]
    public async Task Predicts_wine_quality_as_regression()
    {
        var result = await TrainAsync("regression/wine-quality-red.csv", MlTaskType.Regression, "quality");

        Assert.True(Metric(result.Metrics, "RSquared") > Metric(result.BaselineMetrics, "RSquared"));
        Assert.True(Metric(result.Metrics, "MeanAbsoluteError") < Metric(result.BaselineMetrics, "MeanAbsoluteError"));
        Assert.Equal("alcohol", result.FeatureImportance[0].Column);
    }

    [Fact]
    public async Task Predicts_wine_quality_as_multiclass()
    {
        var result = await TrainAsync("regression/wine-quality-red.csv", MlTaskType.MulticlassClassification, "quality");

        Assert.True(Metric(result.Metrics, "MicroAccuracy") > Metric(result.BaselineMetrics, "MicroAccuracy"));
    }

    [Fact]
    public async Task Predicts_credit_default_from_xls()
    {
        var result = await TrainAsync("classification/credit-card-default.xls", MlTaskType.BinaryClassification, "default payment next month");

        Assert.Equal("1", result.PositiveClass);
        Assert.InRange(Metric(result.Metrics, "AreaUnderRocCurve"), 0.7, 1);
        Assert.Equal("PAY_0", result.FeatureImportance[0].Column);
    }

    [Fact]
    public async Task Predicts_new_rows_with_the_saved_model()
    {
        const string file = "classification/telco-customer-churn.csv";
        Assert.SkipUnless(File.Exists(Path.Combine(SamplesRoot, file)), $"Sample {file} not downloaded.");
        var ct = TestContext.Current.CancellationToken;

        var format = (await _reader.InspectAsync(file, ct)).Value.Format;
        var data = (await _reader.ReadAsync(file, format, cancellationToken: ct)).Value;
        var profile = _profiler.Profile(data, format);
        var plan = new AnalysisPlan
        {
            TaskType = MlTaskType.BinaryClassification,
            TargetColumn = "Churn",
            FeatureColumns = AnalysisPlanRules.SuggestFeatures(profile, "Churn")
        };
        var trained = _engine.Train(data, format, profile, plan, cancellationToken: ct).Value;

        // New rows: the first 200 customers without the Churn column.
        var churnIndex = data.Headers.ToList().IndexOf("Churn");
        var newData = new TabularData(
            data.Headers.Where(h => h != "Churn").ToList(),
            data.Rows.Take(200).Select(r => r.Where((_, i) => i != churnIndex).ToArray()).ToList());

        var predictions = new PredictionEngine(NullLogger<PredictionEngine>.Instance).Predict(
            newData, format, _profiler.Profile(newData, format), profile, plan, trained.Result, new MemoryStream(trained.ModelZip));

        Assert.True(predictions.IsSuccess);
        Assert.Equal(200, predictions.Value.Count);
        Assert.All(predictions.Value, p => Assert.Contains(p.Value, new[] { "Yes", "No" }));
        Assert.All(predictions.Value, p => Assert.InRange(p.Probability ?? -1, 0, 1));

        var agreement = predictions.Value.Where((p, i) => p.Value == data.Rows[i][churnIndex]).Count() / 200.0;
        Assert.True(agreement > 0.7, $"Agreement with the real labels: {agreement:P0}");
    }

    private async Task<TrainingResult> TrainAsync(string file, MlTaskType task, string target)
    {
        Assert.SkipUnless(File.Exists(Path.Combine(SamplesRoot, file)), $"Sample {file} not downloaded.");
        var ct = TestContext.Current.CancellationToken;

        var format = (await _reader.InspectAsync(file, ct)).Value.Format;
        var data = (await _reader.ReadAsync(file, format, cancellationToken: ct)).Value;
        var profile = _profiler.Profile(data, format);
        var plan = new AnalysisPlan
        {
            TaskType = task,
            TargetColumn = target,
            FeatureColumns = AnalysisPlanRules.SuggestFeatures(profile, target)
        };

        var trained = _engine.Train(data, format, profile, plan, cancellationToken: ct);

        Assert.True(trained.IsSuccess);
        Assert.NotEmpty(trained.Value.ModelZip);
        TestContext.Current.SendDiagnosticMessage($"{file}: {trained.Value.Result.BestTrainer}, " +
            string.Join(", ", trained.Value.Result.Metrics.Select(m => $"{m.Name}={m.Value}")) +
            " | baseline " + string.Join(", ", trained.Value.Result.BaselineMetrics.Select(m => $"{m.Name}={m.Value}")) +
            " | top " + string.Join(", ", trained.Value.Result.FeatureImportance.Take(4).Select(f => $"{f.Column}={f.Importance:P0}")));
        return trained.Value.Result;
    }

    private static double Metric(IEnumerable<MetricValue> metrics, string name) => metrics.Single(m => m.Name == name).Value;

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "DataCast.UnitTests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
