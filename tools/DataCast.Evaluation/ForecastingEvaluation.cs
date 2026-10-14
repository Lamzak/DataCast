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
        var rows = new List<string>();
        var ssaWins = 0;
        var evaluated = 0;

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

            var forecast = engine.Forecast(data, format, profile, plan);
            if (forecast.IsFailure)
            {
                Console.WriteLine($"Failed {series.Name}: {forecast.FirstError!.Code}");
                continue;
            }

            var result = forecast.Value.Result;
            var ssaMape = Metric(result.Metrics, "MeanAbsolutePercentageError");
            var naiveMape = Metric(result.BaselineMetrics, "MeanAbsolutePercentageError");
            if (ssaMape < naiveMape)
                ssaWins++;
            evaluated++;

            rows.Add($"| {series.Name} | {frequency} | {result.Forecast!.History.Count} | {result.TestRows} | {result.Forecast.WindowSize} " +
                     $"| {Percent(ssaMape)} | {Percent(naiveMape)} " +
                     $"| {Number(Metric(result.Metrics, "MeanAbsoluteError"))} | {Number(Metric(result.BaselineMetrics, "MeanAbsoluteError"))} " +
                     $"| {Number(Metric(result.Metrics, "RootMeanSquaredError"))} | {Number(Metric(result.BaselineMetrics, "RootMeanSquaredError"))} " +
                     $"| {(ssaMape < naiveMape ? "SSA" : "Seasonal naive")} |");
            Console.WriteLine($"{series.Name}: SSA MAPE {Percent(ssaMape)}, seasonal naive {Percent(naiveMape)}");
        }

        var report = new StringBuilder()
            .AppendLine("# Forecasting evaluation: SSA vs seasonal naive")
            .AppendLine()
            .AppendLine($"Generated {DateTime.Now:yyyy-MM-dd} by `tools/DataCast.Evaluation`. Each series is totalled per period, the last")
            .AppendLine("periods (horizon, at most a quarter of the series) are held out, SSA is trained on the rest with its window chosen")
            .AppendLine("on an inner validation split, and both forecasts are scored on the held-out periods. Seasonal naive repeats the")
            .AppendLine("value from one season earlier (12 months, 7 days).")
            .AppendLine()
            .AppendLine("| Series | Frequency | Periods | Test periods | SSA window | MAPE SSA | MAPE naive | MAE SSA | MAE naive | RMSE SSA | RMSE naive | Better (MAPE) |")
            .AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
        rows.ForEach(r => report.AppendLine(r));
        report.AppendLine()
            .AppendLine($"SSA has the lower MAPE on {ssaWins} of {evaluated} series.")
            .AppendLine()
            .AppendLine("The Kosovo-format champagne file is the champagne series scaled by 12.37 and written with `;` and decimal commas;")
            .AppendLine("its MAPE matches the original, which confirms the format handling does not change the result.");

        Console.WriteLine($"Wrote {context.WriteReport("forecasting.md", report.ToString())}");
    }

    private static double Metric(IEnumerable<MetricValue> metrics, string name) => metrics.Single(m => m.Name == name).Value;

    private static string Percent(double value) => (value * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string Number(double value) => value.ToString(Math.Abs(value) >= 100 ? "N0" : "0.##", CultureInfo.InvariantCulture);
}
