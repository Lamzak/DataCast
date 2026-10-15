using System.Text;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.Files;
using DataCast.Infrastructure.ML.Forecasting;
using DataCast.Infrastructure.ML.Profiling;
using DataCast.Infrastructure.Storage;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.UnitTests.Training;

// SSA forecasts on the real time series in data/samples. Skipped when they have not been downloaded.
public class SsaForecastEngineTests
{
    private static readonly string SamplesRoot = Path.Combine(TestPaths.RepositoryRoot, "data", "samples");

    private readonly TabularFileReader _reader;
    private readonly DatasetProfiler _profiler = new();
    private readonly SsaForecastEngine _engine = new(NullLogger<SsaForecastEngine>.Instance);

    public SsaForecastEngineTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = SamplesRoot }), new TestHostEnvironment());
        _reader = new TabularFileReader(storage, NullLogger<TabularFileReader>.Instance);
    }

    [Fact]
    public async Task Forecasts_airline_passengers()
    {
        var result = await ForecastAsync("forecasting/airline-passengers.csv", "Passengers", "Month", 12);
        var forecast = result.Forecast!;

        Assert.Equal(144, forecast.History.Count);
        Assert.Equal(new DateTime(1961, 1, 1), forecast.Forecast[0].Period);
        Assert.Equal(new DateTime(1961, 12, 1), forecast.Forecast[^1].Period);
        Assert.All(forecast.Forecast, p => Assert.True(p.Lower <= p.Value && p.Value <= p.Upper));
        Assert.InRange(Metric(result.Metrics, "MeanAbsolutePercentageError"), 0, 0.15);
    }

    [Theory]
    [InlineData("forecasting/monthly-car-sales.csv", "Sales", "Month", 12)]
    [InlineData("forecasting/monthly-champagne-sales.csv", "Sales", "Month", 12)]
    [InlineData("forecasting/champagne-sales-kosovo-format.csv", "Shitjet (EUR)", "Data", 12)]
    [InlineData("forecasting/kosovo-trade-monthly.xlsx", "2 Eksportet (FOB)", "Column1", 12)]
    [InlineData("forecasting/kosovo-electricity-monthly.xlsx", "Konsumi i energjisë Elektrike", "Period", 6)]
    public async Task Forecasts_monthly_series(string file, string value, string date, int horizon)
    {
        var result = await ForecastAsync(file, value, date, horizon);

        Assert.Equal(horizon, result.Forecast!.Forecast.Count);
        Assert.Equal(TimeFrequency.Monthly, result.Forecast.Frequency);
        Assert.Equal(0, result.Forecast.FilledGaps);
        Assert.Equal(result.TestRows, result.Forecast.Backtest.Count);
        Assert.All(result.Forecast.Forecast, p => Assert.True(p.Value >= 0));
    }

    [Fact]
    public async Task Forecasts_daily_births()
    {
        var result = await ForecastAsync("forecasting/daily-female-births.csv", "Births", "Date", 30);

        Assert.Equal(TimeFrequency.Daily, result.Forecast!.Frequency);
        Assert.Equal(new DateTime(1960, 1, 1), result.Forecast.Forecast[0].Period);
    }

    [Fact]
    public void Totals_transactions_per_month_and_fills_gaps()
    {
        // One sale of 1 per day for three years, with March 2022 missing entirely.
        var days = Enumerable.Range(0, 3 * 365)
            .Select(i => new DateTime(2021, 1, 1).AddDays(i))
            .Where(d => d is not { Year: 2022, Month: 3 })
            .Select(d => new[] { d.ToString("yyyy-MM-dd"), "1" })
            .ToList();
        var data = new TabularData(["date", "amount"], days.Select(r => (string?[])r).ToList());
        var format = new FileFormat();
        var plan = new AnalysisPlan
        {
            TaskType = MlTaskType.Forecasting, TargetColumn = "amount", DateColumn = "date",
            Frequency = TimeFrequency.Monthly, Aggregation = SeriesAggregation.Sum, Horizon = 6
        };

        var result = _engine.Forecast(data, format, _profiler.Profile(data, format), plan, TestContext.Current.CancellationToken);

        var forecast = result.Value.Result.Forecast!;
        Assert.Equal(36, forecast.History.Count);
        Assert.Equal(31, forecast.History[0].Value);
        Assert.Equal(1, forecast.FilledGaps);
        Assert.Equal((28 + 30) / 2.0, forecast.History[14].Value);
    }

    [Fact]
    public void Uses_seasonal_naive_when_it_beats_ssa_on_validation()
    {
        // The same twelve months every year: repeating last season is exact, SSA can only approximate it.
        double[] pattern = [10, 12, 15, 20, 26, 31, 33, 30, 24, 18, 13, 11];
        var result = Forecast(Enumerable.Range(0, 48).Select(i => pattern[i % 12]), horizon: 12);

        Assert.Equal(TimeSeriesRules.SeasonalNaiveMethod, result.Value.Result.BestTrainer);
        Assert.Empty(result.Value.ModelZip);
        Assert.Equal(pattern, result.Value.Result.Forecast!.Forecast.Select(p => p.Value));
        Assert.Equal(0, Metric(result.Value.Result.Metrics, "MeanAbsoluteError"));
        Assert.Equal(result.Value.Result.BaselineMetrics, result.Value.Result.Metrics);
        Assert.Equal([TimeSeriesRules.SeasonalNaiveMethod, TimeSeriesRules.SsaMethod], result.Value.Result.Algorithms.Select(a => a.Algorithm));
        Assert.Equal(0, result.Value.Result.Algorithms[0].Score);
    }

    [Fact]
    public void Keeps_ssa_when_the_series_trends()
    {
        // A steady rise with a small yearly wave: repeating last season always lags a year of growth.
        var result = Forecast(Enumerable.Range(0, 60).Select(i => 100 + 5.0 * i + 3 * Math.Sin(2 * Math.PI * i / 12)), horizon: 12);

        Assert.Equal(TimeSeriesRules.SsaMethod, result.Value.Result.BestTrainer);
        Assert.NotEmpty(result.Value.ModelZip);
        Assert.Equal(TimeSeriesRules.SsaMethod, result.Value.Result.Algorithms[0].Algorithm);
        Assert.True(result.Value.Result.Algorithms[0].Runs > 1);
        Assert.True(Metric(result.Value.Result.Metrics, "MeanAbsoluteError") < Metric(result.Value.Result.BaselineMetrics, "MeanAbsoluteError"));
    }

    private Result<TrainedModel> Forecast(IEnumerable<double> monthlyValues, int horizon)
    {
        var rows = monthlyValues.Select((v, i) => (string?[])[new DateTime(2020, 1, 1).AddMonths(i).ToString("yyyy-MM-dd"), v.ToString(System.Globalization.CultureInfo.InvariantCulture)]).ToList();
        var data = new TabularData(["date", "value"], rows);
        var format = new FileFormat();
        var plan = new AnalysisPlan
        {
            TaskType = MlTaskType.Forecasting, TargetColumn = "value", DateColumn = "date",
            Frequency = TimeFrequency.Monthly, Aggregation = SeriesAggregation.Sum, Horizon = horizon
        };

        return _engine.Forecast(data, format, _profiler.Profile(data, format), plan, TestContext.Current.CancellationToken);
    }

    private async Task<TrainingResult> ForecastAsync(string file, string value, string date, int horizon)
    {
        Assert.SkipUnless(File.Exists(Path.Combine(SamplesRoot, file)), $"Sample {file} not downloaded.");
        var ct = TestContext.Current.CancellationToken;

        var format = (await _reader.InspectAsync(file, ct)).Value.Format;
        var data = (await _reader.ReadAsync(file, format, cancellationToken: ct)).Value;
        var profile = _profiler.Profile(data, format);
        var plan = new AnalysisPlan
        {
            TaskType = MlTaskType.Forecasting,
            TargetColumn = value,
            DateColumn = date,
            Frequency = TimeSeriesRules.SuggestFrequency(profile.Columns.Single(c => c.Name == date).Date!),
            Horizon = horizon
        };

        var forecast = _engine.Forecast(data, format, profile, plan, ct);
        Assert.True(forecast.IsSuccess, forecast.IsFailure ? forecast.FirstError!.Code : null);
        var result = forecast.Value.Result;
        TestContext.Current.TestOutputHelper?.WriteLine(
            $"{file}: {result.BestTrainer}, window {result.Forecast!.WindowSize}, test {result.TestRows} | model " +
            string.Join(", ", result.Metrics.Select(m => $"{m.Name}={m.Value}")) + " | seasonal naive " +
            string.Join(", ", result.BaselineMetrics.Select(m => $"{m.Name}={m.Value}")));
        return result;
    }

    private static double Metric(IEnumerable<MetricValue> metrics, string name) => metrics.Single(m => m.Name == name).Value;
}
