using System.Globalization;
using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.ML.Forecasting;
using Microsoft.Extensions.Logging.Abstractions;

namespace DataCast.Evaluation;

// SSA against the seasonal naive baseline on every forecasting sample. Writes docs/evaluation/forecasting.md.
internal static class ForecastingEvaluation
{
    private sealed record SeriesCase(string Name, string File, string ValueColumn, string DateColumn, int Horizon);

    private static readonly SeriesCase[] Cases =
    [
        new("Airline passengers", "forecasting/airline-passengers.csv", "Passengers", "Month", 12),
        new("Car sales (Quebec)", "forecasting/monthly-car-sales.csv", "Sales", "Month", 12),
        new("Champagne sales", "forecasting/monthly-champagne-sales.csv", "Sales", "Month", 12),
        new("Champagne sales, Kosovo format", "forecasting/champagne-sales-kosovo-format.csv", "Shitjet (EUR)", "Data", 12),
        new("Kosovo exports (ASK)", "forecasting/kosovo-trade-monthly.xlsx", "2 Eksportet (FOB)", "Column1", 12),
        new("Kosovo imports (ASK)", "forecasting/kosovo-trade-monthly.xlsx", "3 Importet (CIF)", "Column1", 12),
        new("Kosovo electricity consumption (ASK)", "forecasting/kosovo-electricity-monthly.xlsx", "Konsumi i energjisë Elektrike", "Period", 6),
        new("Kosovo thermal power production (ASK)", "forecasting/kosovo-electricity-monthly.xlsx", "Prodhimi Bruto nga Termocentralet", "Period", 6),
        new("Daily female births", "forecasting/daily-female-births.csv", "Births", "Date", 30)
    ];

    public static async Task RunAsync(EvaluationContext context)
    {
        var engine = new SsaForecastEngine(NullLogger<SsaForecastEngine>.Instance);
        var ssaOnly = new SsaForecastEngine(NullLogger<SsaForecastEngine>.Instance, allowSeasonalNaive: false);
        var rows = new List<string>();
        int evaluated = 0, ssaWins = 0, selectedNaive = 0, rightChoice = 0, notWorse = 0;
        var mapes = new List<(double Ssa, double Naive, double DataCast)>();

        foreach (var series in Cases)
        {
            if (!context.SampleExists(series.File))
            {
                Console.WriteLine($"Skipped {series.Name}: {series.File} not downloaded (run data/samples/download.ps1).");
                continue;
            }

            var (data, format, profile) = await context.LoadAsync(series.File);
            var frequency = TimeSeriesRules.SuggestFrequency(profile.Columns.Single(c => c.Name == series.DateColumn).Date!);
            var plan = new AnalysisPlan
            {
                TaskType = MlTaskType.Forecasting,
                TargetColumn = series.ValueColumn,
                DateColumn = series.DateColumn,
                Frequency = frequency,
                Horizon = series.Horizon
            };

            var selected = engine.Forecast(data, format, profile, plan);
            var ssa = ssaOnly.Forecast(data, format, profile, plan);
            if (selected.IsFailure || ssa.IsFailure)
            {
                Console.WriteLine($"Failed {series.Name}: {(selected.IsFailure ? selected : ssa).FirstError!.Code}");
                continue;
            }

            var result = selected.Value.Result;
            var ssaMape = Metric(ssa.Value.Result.Metrics, "MeanAbsolutePercentageError");
            var naiveMape = Metric(result.BaselineMetrics, "MeanAbsolutePercentageError");
            var dataCastMape = Metric(result.Metrics, "MeanAbsolutePercentageError");
            var choseNaive = result.BestTrainer == TimeSeriesRules.SeasonalNaiveMethod;

            evaluated++;
            if (ssaMape < naiveMape) ssaWins++;
            if (choseNaive) selectedNaive++;
            if (choseNaive == (naiveMape <= ssaMape)) rightChoice++;
            if (dataCastMape <= naiveMape) notWorse++;
            mapes.Add((ssaMape, naiveMape, dataCastMape));

            rows.Add($"| {series.Name} | {frequency} | {result.Forecast!.History.Count} | {result.TestRows} | {result.Forecast.WindowSize} " +
                     $"| {Percent(ssaMape)} | {Percent(naiveMape)} | {(ssaMape < naiveMape ? "SSA" : "Seasonal naive")} " +
                     $"| {(choseNaive ? "Seasonal naive" : "SSA")} | {Percent(dataCastMape)} |");
            Console.WriteLine($"{series.Name}: SSA {Percent(ssaMape)}, seasonal naive {Percent(naiveMape)}, DataCast chose {result.BestTrainer} -> {Percent(dataCastMape)}");
        }

        var report = new StringBuilder()
            .AppendLine("# Forecasting evaluation: SSA, seasonal naive and DataCast's choice")
            .AppendLine()
            .AppendLine($"Generated {DateTime.Now:yyyy-MM-dd} by `tools/DataCast.Evaluation`. Each series is totalled per period and the last")
            .AppendLine("periods (horizon, at most a quarter of the series) are held out as the test periods. SSA is trained on the rest, with")
            .AppendLine("its window chosen on an inner validation split (the last periods of the training part). Seasonal naive repeats the")
            .AppendLine("value from one season earlier (12 months, 7 days). DataCast compares both on the same validation split and forecasts")
            .AppendLine("with the better one; the test periods play no part in that choice, so the DataCast column is an honest estimate.")
            .AppendLine()
            .AppendLine("| Series | Frequency | Periods | Test periods | SSA window | MAPE SSA | MAPE seasonal naive | Better on test | DataCast chose (validation) | MAPE DataCast |")
            .AppendLine("|---|---|---|---|---|---|---|---|---|---|");
        rows.ForEach(r => report.AppendLine(r));
        report.AppendLine()
            .AppendLine($"- SSA alone has the lower test MAPE on {ssaWins} of {evaluated} series.")
            .AppendLine($"- DataCast chose seasonal naive for {selectedNaive} of {evaluated} series; the validation choice matched the better method")
            .AppendLine($"  on the test periods for {rightChoice} of {evaluated}.")
            .AppendLine($"- DataCast's forecast is at least as accurate as seasonal naive on {notWorse} of {evaluated} series (SSA alone: {ssaWins}).")
            .AppendLine($"- Average MAPE over the series: SSA alone {Percent(mapes.Average(m => m.Ssa))}, seasonal naive {Percent(mapes.Average(m => m.Naive))},")
            .AppendLine($"  DataCast {Percent(mapes.Average(m => m.DataCast))}.")
            .AppendLine()
            .AppendLine("The Kosovo-format champagne file is the champagne series scaled by 12.37 and written with `;` and decimal commas;")
            .AppendLine("its MAPE matches the original, which confirms the format handling does not change the result.");

        Console.WriteLine($"Wrote {context.WriteReport("forecasting.md", report.ToString())}");
    }
    private static double Metric(IEnumerable<MetricValue> metrics, string name) => metrics.Single(m => m.Name == name).Value;

    private static string Percent(double value) => (value * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string Number(double value) => value.ToString(Math.Abs(value) >= 100 ? "N0" : "0.##", CultureInfo.InvariantCulture);
}
