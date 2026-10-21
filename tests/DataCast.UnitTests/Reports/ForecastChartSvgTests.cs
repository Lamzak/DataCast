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
        var printed = XDocument.Parse(ForecastChartSvg.Build(Output(values: [1, 2, 3, 4]), colors: Colors));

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

    // Labels fall on calendar boundaries (here every January), not on every n-th month.
    [Fact]
    public void Labels_monthly_axes_on_januaries()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var svg = XDocument.Parse(ForecastChartSvg.Build(Output(values: Enumerable.Range(0, 55).Select(i => 400.0 + i % 12 * 20).ToArray())));

        var xLabels = svg.Descendants(Svg + "text").Where(t => (string?)t.Attribute("text-anchor") == "middle" && t.Attribute("transform") is null)
            .Select(t => t.Value).ToList();
        Assert.Equal(["Jan 2024", "Jan 2025", "Jan 2026", "Jan 2027", "Jan 2028"], xLabels);
    }

    [Fact]
    public void Names_the_values_along_the_y_axis()
    {
        var svg = XDocument.Parse(ForecastChartSvg.Build(Output(values: [1, 2, 3, 4]), "Konsumi (MWh)"));

        var label = svg.Descendants(Svg + "text").Single(t => t.Attribute("transform") is not null);
        Assert.Equal("Konsumi (MWh)", label.Value);
    }

    // "Which month was highest?" puts a red dot and its period and value on that month, nothing elsewhere.
    [Fact]
    public void Marks_the_periods_the_question_asked_about()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var output = Output(values: [10, 12, 30, 13, 15, 17]);
        var plan = new AnalysisPlan { TaskType = Domain.Enums.MlTaskType.Description, DateColumn = "Month", Highlight = Extreme.Highest };
        var result = new TrainingResult
        {
            Description = new DescriptionOutput
            {
                DateColumn = "Month",
                Values = output.History.Select(p => new DescribedValue(p.Period.ToString("yyyy-MM-dd"), p.Value, 1, p.Period)).ToList()
            }
        };

        var markers = ForecastChartSvg.Markers(Application.Features.Analyses.AnalysisHighlights.Of(plan, result), plan.Highlight);
        var svg = XDocument.Parse(ForecastChartSvg.Build(output with { Forecast = [], Backtest = [] }, colors: Colors, markers: markers));

        var dot = Assert.Single(svg.Descendants(Svg + "circle"));
        Assert.Equal("#D32F2F", (string?)dot.Attribute("fill"));
        Assert.Equal("Mar 2024: 30", svg.Descendants(Svg + "text").Single(t => (string?)t.Attribute("class") == "marker-label").Value);
    }

    // Three marks on neighbouring months used to print their labels on top of each other.
    [Fact]
    public void Keeps_the_labels_of_neighbouring_marks_apart()
    {
        var output = Output(values: [10, 12, 11, 13, 15, 17]);
        var markers = output.Forecast.Select(p => new ChartMarker(p.Period, Below: false)).ToList();

        var labels = XDocument.Parse(ForecastChartSvg.Build(output, colors: Colors, markers: markers))
            .Descendants(Svg + "text").Where(t => (string?)t.Attribute("class") == "marker-label")
            .Select(t => (Box: Box(t), Y: Number(t, "y")))
            .ToList();

        Assert.Equal(3, labels.Count);
        Assert.All(labels, l => Assert.InRange(l.Y, 12, 300 - 32));
        foreach (var a in labels)
            foreach (var b in labels.Where(b => b != a))
                Assert.False(a.Box.X1 < b.Box.X2 && b.Box.X1 < a.Box.X2 && Math.Abs(a.Y - b.Y) < 15, $"labels at y {a.Y} and {b.Y} overlap");
    }

    // The horizontal extent of a label, estimated like the chart does (about 7 units per character).
    private static (double X1, double X2) Box(XElement text)
    {
        var (x, width) = (Number(text, "x"), text.Value.Length * 7.0);
        return (string?)text.Attribute("text-anchor") switch
        {
            "start" => (x, x + width),
            "end" => (x - width, x),
            _ => (x - width / 2, x + width / 2)
        };
    }

    private static double Number(XElement element, string attribute) =>
        double.Parse((string)element.Attribute(attribute)!, System.Globalization.CultureInfo.InvariantCulture);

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
