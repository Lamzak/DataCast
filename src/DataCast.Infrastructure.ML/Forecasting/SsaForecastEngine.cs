using System.Diagnostics;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.ML.Profiling;
using Microsoft.Extensions.Logging;
using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;

namespace DataCast.Infrastructure.ML.Forecasting;

// Singular Spectrum Analysis (ML.NET ForecastBySsa). Rows are combined per period into a regular series,
// the window size is chosen on an inner validation split, the last periods are held out for the reported
// metrics (against a seasonal naive baseline), and the final model is refit on the whole series. When seasonal
// naive beats SSA on the validation split, the forecast uses seasonal naive instead.
internal sealed class SsaForecastEngine(ILogger<SsaForecastEngine> logger, bool allowSeasonalNaive = true) : IForecastEngine
{
    private const float ConfidenceLevel = 0.95f;
    private const int Seed = 42;

    public Result<TrainedModel> Forecast(
        TabularData data,
        FileFormat format,
        DatasetProfile profile,
        AnalysisPlan plan,
        CancellationToken cancellationToken = default)
    {
        var frequency = plan.Frequency!.Value;
        var horizon = plan.Horizon!.Value;
        var season = TimeSeriesRules.SeasonLength(frequency);

        var (series, filledGaps) = BuildSeries(data, format, profile, plan, frequency);
        if (series.Count < TimeSeriesRules.MinPeriods(frequency))
            return AnalysisErrors.NotEnoughHistory;

        var stopwatch = Stopwatch.StartNew();
        var values = series.Select(p => p.Value).ToList();
        var testSize = Math.Clamp(horizon, 1, values.Count / 4);
        var train = values[..^testSize];
        var actual = values[^testSize..];

        var candidates = WindowCandidates(train.Count - Math.Clamp(testSize, 1, train.Count / 4), season);
        var (window, ssaError, naiveError, algorithms) = Validate(train, testSize, candidates, season);
        var nonNegative = values.All(v => v >= 0);

        // Seasonal naive is used when it beat SSA on the validation periods; the test periods stay unseen by the choice.
        var useNaive = allowSeasonalNaive && naiveError < ssaError;
        var ml = new MLContext(Seed);
        var seasonalNaive = Enumerable.Range(0, testSize).Select(j => SeasonalNaive(train, season, j)).ToList();
        var backtest = useNaive
            ? NaiveForecast(train, season, testSize, nonNegative)
            : Fit(ml, train, window, testSize, nonNegative, save: false).Prediction;
        var (forecast, modelZip) = useNaive
            ? (NaiveForecast(values, season, horizon, nonNegative), (byte[]?)null)
            : Fit(ml, values, window, horizon, nonNegative, save: true);
        stopwatch.Stop();

        logger.LogInformation("Forecast with {Method} (validation MAE SSA {Ssa:0.##}, seasonal naive {Naive:0.##}), window {Window}, {Periods} periods, {Gaps} gaps filled",
            useNaive ? TimeSeriesRules.SeasonalNaiveMethod : TimeSeriesRules.SsaMethod, ssaError, naiveError, window, values.Count, filledGaps);

        var testPeriods = series[^testSize..].Select(p => p.Period).ToList();
        var futurePeriods = FuturePeriods(series[^1].Period, frequency, horizon);

        var result = new TrainingResult
        {
            TaskType = MlTaskType.Forecasting,
            BestTrainer = useNaive ? TimeSeriesRules.SeasonalNaiveMethod : TimeSeriesRules.SsaMethod,
            ModelsTried = Math.Max(1, candidates.Count) + 1,
            TrainingSeconds = Math.Round(stopwatch.Elapsed.TotalSeconds, 1),
            TrainRows = train.Count,
            TestRows = testSize,
            Metrics = ErrorMetrics(actual, backtest.Value),
            BaselineMetrics = ErrorMetrics(actual, seasonalNaive),
            Algorithms = algorithms,
            Unit = UnitRules.Detect(plan.TargetColumn, data.Title),
            Source = data.Title,
            Forecast = new ForecastOutput
            {
                Frequency = frequency,
                WindowSize = window,
                FilledGaps = filledGaps,
                ConfidenceLevel = ConfidenceLevel,
                History = series,
                Backtest = Points(testPeriods, backtest, actual),
                Forecast = Points(futurePeriods, forecast, null)
            }
        };

        // Seasonal naive has no model file: the forecast is all there is to keep.
        return new TrainedModel(result, modelZip ?? []);
    }

    // One value per period from the first to the last date; missing periods are filled by linear interpolation.
    private static (List<SeriesPoint> Series, int FilledGaps) BuildSeries(
        TabularData data, FileFormat format, DatasetProfile profile, AnalysisPlan plan, TimeFrequency frequency)
    {
        var parser = new ValueParser(format);
        var dateFormat = profile.Columns.Single(c => c.Name == plan.DateColumn).Date!.Format;
        var dateIndex = IndexOf(data, plan.DateColumn!);
        var valueIndex = IndexOf(data, plan.TargetColumn);

        var buckets = new SortedDictionary<DateTime, (double Sum, int Count)>();
        foreach (var row in data.Rows)
        {
            if (ValueParser.IsMissing(row[dateIndex]) || ValueParser.IsMissing(row[valueIndex])
                || !ValueParser.TryParseDate(row[dateIndex]!, dateFormat, out var date)
                || !parser.TryParseNumber(row[valueIndex]!, out var value))
                continue;

            var period = TimeSeriesRules.PeriodStart(date, frequency);
            var (sum, count) = buckets.GetValueOrDefault(period);
            buckets[period] = (sum + value, count + 1);
        }

        if (buckets.Count == 0)
            return ([], 0);

        var known = buckets.ToDictionary(
            b => b.Key,
            b => plan.Aggregation == SeriesAggregation.Mean ? b.Value.Sum / b.Value.Count : b.Value.Sum);

        var periods = new List<DateTime>();
        for (var period = buckets.Keys.First(); period <= buckets.Keys.Last(); period = TimeSeriesRules.NextPeriod(period, frequency))
            periods.Add(period);

        var values = periods.Select(p => known.TryGetValue(p, out var v) ? v : (double?)null).ToArray();
        var filled = values.Count(v => v is null);
        Interpolate(values);

        return (periods.Select((p, i) => new SeriesPoint(p, values[i]!.Value)).ToList(), filled);
    }

    private static void Interpolate(double?[] values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] is not null)
                continue;

            var next = Array.FindIndex(values, i, v => v is not null);
            var before = values[i - 1]!.Value;
            var after = values[next]!.Value;
            for (var j = i; j < next; j++)
                values[j] = before + (after - before) * (j - i + 1) / (next - i + 1);
        }
    }

    // A season, two seasons, and a quarter or third of the series; SSA needs more than 2 * window points.
    private static List<int> WindowCandidates(int trainLength, int season) =>
        new[] { season, 2 * season, trainLength / 4, trainLength / 3 }
            .Where(w => w >= 2 && 2 * w < trainLength)
            .Distinct()
            .ToList();

    // On the last periods of the training part (so the held-out test periods stay unseen): the SSA window with the
    // lowest error, that error, the seasonal naive error on the same periods, and both as algorithm trials (mean
    // absolute error, lower is better). Too short to validate: SSA stays and there is nothing to compare.
    private static (int Window, double SsaError, double NaiveError, List<AlgorithmTrial> Algorithms) Validate(
        List<double> train, int testSize, List<int> candidates, int season)
    {
        var fallback = Math.Max(2, Math.Min(season, (train.Count - 1) / 2));
        var validationSize = Math.Clamp(testSize, 1, train.Count / 4);
        var inner = train[..^validationSize];
        var validation = train[^validationSize..];
        var ml = new MLContext(Seed);
        var stopwatch = Stopwatch.StartNew();

        var windows = candidates
            .Where(w => 2 * w < inner.Count)
            .Select(w => (Window: w, Error: MeanAbsoluteError(validation, Fit(ml, inner, w, validationSize, nonNegative: false, save: false).Prediction.Value)))
            .ToList();
        var ssaSeconds = stopwatch.Elapsed.TotalSeconds;
        if (windows.Count == 0)
            return (fallback, 0, double.PositiveInfinity, []);

        var best = windows.MinBy(w => w.Error);
        var naive = Enumerable.Range(0, validationSize).Select(j => SeasonalNaive(inner, season, j)).ToList();
        var naiveError = MeanAbsoluteError(validation, naive);

        // Sorted on the unrounded errors, so a near tie still lists the chosen method first.
        var ssa = new AlgorithmTrial(TimeSeriesRules.SsaMethod, "MeanAbsoluteError", Math.Round(best.Error, 4), windows.Count, Math.Round(ssaSeconds, 1), best.Window);
        var seasonalNaive = new AlgorithmTrial(TimeSeriesRules.SeasonalNaiveMethod, "MeanAbsoluteError", Math.Round(naiveError, 4), 1, 0);
        return (best.Window, best.Error, naiveError, naiveError < best.Error ? [seasonalNaive, ssa] : [ssa, seasonalNaive]);
    }
    // Repeats the last season; the range widens by season like the textbook seasonal naive interval
    // (Hyndman and Athanasopoulos): z * root mean square of the seasonal differences * sqrt(seasons ahead).
    private static (List<double> Value, List<double> Lower, List<double> Upper) NaiveForecast(
        List<double> values, int season, int horizon, bool nonNegative)
    {
        const double z95 = 1.96;
        var differences = values.Count > season ? values.Skip(season).Select((v, i) => v - values[i]).ToList() : [];
        var sd = differences.Count > 1 ? Math.Sqrt(differences.Sum(d => d * d) / differences.Count) : 0;

        var point = Enumerable.Range(0, horizon).Select(j => SeasonalNaive(values, season, j)).ToList();
        var width = Enumerable.Range(0, horizon).Select(j => z95 * sd * Math.Sqrt(j / season + 1)).ToList();
        double Clamp(double v) => nonNegative ? Math.Max(0, v) : v;

        return (point,
            point.Zip(width, (p, w) => Clamp(p - w)).ToList(),
            point.Zip(width, (p, w) => p + w).ToList());
    }

    private static ((List<double> Value, List<double> Lower, List<double> Upper) Prediction, byte[]? ModelZip) Fit(
        MLContext ml, List<double> values, int window, int horizon, bool nonNegative, bool save)
    {
        var view = ml.Data.LoadFromEnumerable(values.Select(v => new SeriesInput { Value = (float)v }));
        var pipeline = ml.Forecasting.ForecastBySsa(
            outputColumnName: nameof(SeriesForecast.Forecast),
            inputColumnName: nameof(SeriesInput.Value),
            windowSize: window,
            seriesLength: values.Count,
            trainSize: values.Count,
            horizon: horizon,
            confidenceLevel: ConfidenceLevel,
            confidenceLowerBoundColumn: nameof(SeriesForecast.Lower),
            confidenceUpperBoundColumn: nameof(SeriesForecast.Upper));

        var model = pipeline.Fit(view);
        var engine = model.CreateTimeSeriesEngine<SeriesInput, SeriesForecast>(ml);
        var prediction = engine.Predict();

        // Sales or counts cannot go below zero.
        double Clamp(float v) => nonNegative ? Math.Max(0, v) : v;
        var result = (
            prediction.Forecast.Select(Clamp).ToList(),
            prediction.Lower.Select(Clamp).ToList(),
            prediction.Upper.Select(Clamp).ToList());

        if (!save)
            return (result, null);

        using var stream = new MemoryStream();
        engine.CheckPoint(ml, stream);
        return (result, stream.ToArray());
    }

    // "Same as one season ago": the standard baseline for seasonal series.
    private static double SeasonalNaive(List<double> train, int season, int step) =>
        train.Count >= season ? train[train.Count - season + step % season] : train[^1];

    private static List<MetricValue> ErrorMetrics(List<double> actual, List<double> predicted)
    {
        var errors = actual.Zip(predicted, (a, p) => a - p).ToList();
        var percentage = actual.Zip(predicted).Where(x => x.First != 0).Select(x => Math.Abs((x.First - x.Second) / x.First)).ToList();

        var metrics = new List<MetricValue>
        {
            new("MeanAbsoluteError", Math.Round(errors.Average(Math.Abs), 4)),
            new("RootMeanSquaredError", Math.Round(Math.Sqrt(errors.Average(e => e * e)), 4))
        };
        if (percentage.Count > 0)
            metrics.Insert(0, new MetricValue("MeanAbsolutePercentageError", Math.Round(percentage.Average(), 4)));

        return metrics;
    }

    private static double MeanAbsoluteError(List<double> actual, List<double> predicted) =>
        actual.Zip(predicted, (a, p) => Math.Abs(a - p)).Average();

    private static List<ForecastPoint> Points(
        List<DateTime> periods, (List<double> Value, List<double> Lower, List<double> Upper) prediction, List<double>? actual) =>
        periods.Select((period, i) => new ForecastPoint(
            period,
            Math.Round(prediction.Value[i], 4),
            Math.Round(prediction.Lower[i], 4),
            Math.Round(prediction.Upper[i], 4),
            actual?[i])).ToList();

    private static List<DateTime> FuturePeriods(DateTime last, TimeFrequency frequency, int horizon)
    {
        var periods = new List<DateTime>(horizon);
        for (var period = TimeSeriesRules.NextPeriod(last, frequency); periods.Count < horizon; period = TimeSeriesRules.NextPeriod(period, frequency))
            periods.Add(period);
        return periods;
    }

    private static int IndexOf(TabularData data, string column) =>
        data.Headers.Select((name, index) => (name, index)).Single(h => h.name == column).index;

    private sealed class SeriesInput
    {
        public float Value { get; set; }
    }

    private sealed class SeriesForecast
    {
        public float[] Forecast { get; set; } = [];
        public float[] Lower { get; set; } = [];
        public float[] Upper { get; set; } = [];
    }
}
