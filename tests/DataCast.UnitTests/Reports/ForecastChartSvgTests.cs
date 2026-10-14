using System.Xml.Linq;
using DataCast.Application.Common.Models;
using DataCast.Web.Common;

namespace DataCast.UnitTests.Reports;

public class ForecastChartSvgTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    private static readonly ChartColors Colors = new("#eee", "#666", "#999", "#00f", "#fa0", "#0a0");

    [Fact]
    public void Draws_history_backtest_forecast_and_band()
    {
        var svg = XDocument.Parse(ForecastChartSvg.Build(Output(values: [10, 12, 14, 13, 15, 17])));

        var lines = svg.Descendants(Svg + "polyline").Select(p => (string?)p.Attribute("class")).ToList();
        Assert.Equal(["history", "backtest", "forecast"], lines);
        Assert.Single(svg.Descendants(Svg + "polygon"));
        Assert.Equal(6, svg.Descendants(Svg + "polyline").First().Attribute("points")!.Value.Split(' ').Length);
    }

    [Fact]
    public void Adds_colours_only_when_given()
    {
        var themed = XDocument.Parse(ForecastChartSvg.Build(Output(values: [1, 2, 3, 4])));
        var printed = XDocument.Parse(ForecastChartSvg.Build(Output(values: [1, 2, 3, 4]), Colors));

        Assert.All(themed.Descendants(Svg + "polyline"), p => Assert.Null(p.Attribute("stroke")));
        var forecast = printed.Descendants(Svg + "polyline").Single(p => (string?)p.Attribute("class") == "forecast");
        Assert.Equal("#0a0", (string?)forecast.Attribute("stroke"));
        Assert.Equal("6 4", (string?)forecast.Attribute("stroke-dasharray"));
    }

    [Fact]
    public void Handles_a_flat_series()
    {
        var svg = XDocument.Parse(ForecastChartSvg.Build(Output(values: [5, 5, 5, 5], forecast: 5, spread: 0)));

        var coordinates = svg.Descendants(Svg + "polyline")
            .SelectMany(p => p.Attribute("points")!.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Assert.DoesNotContain(coordinates, c => c.Contains("NaN") || c.Contains("Infinity"));
    }

    private static ForecastOutput Output(double[] values, double forecast = 20, double spread = 1)
    {
        var start = new DateTime(2024, 1, 1);
        var history = values.Select((v, i) => new SeriesPoint(start.AddMonths(i), v)).ToList();
        return new ForecastOutput
        {
            Frequency = TimeFrequency.Monthly,
            ConfidenceLevel = 0.95,
            History = history,
            Backtest = history.TakeLast(2).Select(p => new ForecastPoint(p.Period, p.Value + spread, p.Value, p.Value + spread, p.Value)).ToList(),
            Forecast = Enumerable.Range(1, 3)
                .Select(i => new ForecastPoint(start.AddMonths(values.Length - 1 + i), forecast, forecast - spread, forecast + spread))
                .ToList()
        };
    }
}
