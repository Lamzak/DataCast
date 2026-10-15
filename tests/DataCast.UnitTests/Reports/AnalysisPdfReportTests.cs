using System.Globalization;
using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Domain.Enums;
using DataCast.Web.Reports;
using DataCast.Web.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using QuestPDF.Infrastructure;

namespace DataCast.UnitTests.Reports;

// Builds real PDFs with the app's resources, so a QuestPDF layout error shows up here rather than on the page.
public class AnalysisPdfReportTests
{
    private readonly AnalysisPdfReport _report;

    public AnalysisPdfReportTests()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var factory = new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance);
        _report = new AnalysisPdfReport(new StringLocalizer<SharedResource>(factory));
    }

    [Theory]
    [InlineData("sq")]
    [InlineData("en")]
    public void Writes_a_classification_report(string culture)
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(culture);
        var result = new TrainingResult
        {
            TaskType = MlTaskType.BinaryClassification,
            BestTrainer = "FastTreeBinary",
            ModelsTried = 12,
            TrainRows = 800,
            TestRows = 200,
            PositiveClass = "Yes",
            Metrics = [new("Accuracy", 0.81), new("AreaUnderRocCurve", 0.84), new("F1Score", 0.55), new("PositiveRecall", 0.5)],
            BaselineMetrics = [new("Accuracy", 0.74)],
            FeatureImportance = [new("Contract", 0.6), new("tenure", 0.4), new("gender", 0)],
            Algorithms = [new("FastTreeBinary", "AreaUnderRocCurve", 0.84, 3, 6.2), new("LightGbmBinary", "AreaUnderRocCurve", 0.83, 2, 0.05)]
        };
        var report = new AnalysisReport { Text = "Klientët me kontratë mujore largohen më shpesh.", Model = "test", UnverifiedNumbers = ["47%"] };

        var pdf = _report.Generate(Analysis(MlTaskType.BinaryClassification, result, report));

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Fact]
    public void Writes_a_forecast_report_with_the_chart()
    {
        var start = new DateTime(2020, 1, 1);
        var history = Enumerable.Range(0, 36).Select(i => new SeriesPoint(start.AddMonths(i), 100 + i + 10 * Math.Sin(i))).ToList();
        var result = new TrainingResult
        {
            TaskType = MlTaskType.Forecasting,
            TestRows = 6,
            Metrics = [new("MeanAbsolutePercentageError", 0.05)],
            BaselineMetrics = [new("MeanAbsolutePercentageError", 0.08)],
            Forecast = new ForecastOutput
            {
                Frequency = TimeFrequency.Monthly,
                WindowSize = 12,
                ConfidenceLevel = 0.95,
                History = history,
                Backtest = history.TakeLast(6).Select(p => new ForecastPoint(p.Period, p.Value + 2, p.Value - 5, p.Value + 5, p.Value)).ToList(),
                Forecast = Enumerable.Range(36, 12).Select(i => new ForecastPoint(start.AddMonths(i), 140, 130, 150)).ToList()
            }
        };

        var pdf = _report.Generate(Analysis(MlTaskType.Forecasting, result, report: null));

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Fact]
    public void Writes_a_description_report()
    {
        var periods = Enumerable.Range(0, 24).Select(i => new DescribedValue($"{2023 + i / 12}-{i % 12 + 1:00}-01", 100 + i * 3 % 17, 2, new DateTime(2023, 1, 1).AddMonths(i))).ToList();
        var result = new TrainingResult
        {
            TaskType = MlTaskType.Description,
            Unit = "EUR",
            Source = "Shitjet mujore",
            Description = new DescriptionOutput
            {
                Measure = DescriptionMeasure.Sum, DateColumn = "Data", Frequency = TimeFrequency.Monthly, RowsUsed = 48,
                Statistics = new ColumnStatistics(48, 5000, 104, 103, 100, 116),
                Values = periods,
                Years = [new("2023", 1300, 12, new DateTime(2023, 1, 1)), new("2024", 1350, 12, new DateTime(2024, 1, 1))]
            }
        };

        var pdf = _report.Generate(Analysis(MlTaskType.Description, result, report: null));

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Fact]
    public void File_name_has_no_spaces_or_invalid_characters()
    {
        var name = AnalysisPdfReport.FileName(Analysis(MlTaskType.Regression, new TrainingResult(), null) with { DatasetName = "Shitjet: 2024/25" });

        Assert.Matches(@"^DataCast-Shitjet-2024-25-Churn-2026-10-1[56]-\d{4}\.pdf$", name);
    }

    private static AnalysisDto Analysis(MlTaskType task, TrainingResult result, AnalysisReport? report) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "telco", "Cilët klientë ka gjasa të largohen?", task, "Churn",
            AnalysisStatus.Completed, null, result, report, null, new DateTime(2026, 10, 15, 9, 0, 0, DateTimeKind.Utc), null, null);
}
