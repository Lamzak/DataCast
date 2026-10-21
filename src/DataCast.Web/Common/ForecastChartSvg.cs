using System.Globalization;
using System.Net;
using System.Text;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;

namespace DataCast.Web.Common;

// Fixed colours for places without the app's CSS, such as the PDF report.
public sealed record ChartColors(string Grid, string Axis, string Divider, string History, string Backtest, string Forecast, string Marker = "#D32F2F");

// A period the question asked about, drawn as a red dot with its value; lowest values get the label below the dot.
public sealed record ChartMarker(DateTime Period, bool Below);

// The forecast chart as plain SVG, so there is no chart library licence. Elements carry CSS classes for the page
// (see app.css) and, when colours are given, presentation attributes as well.
public static class ForecastChartSvg
{
    private const double Width = 800, Height = 300, Left = 76, Right = 16, Top = 12, Bottom = 32;
    private const int MaxAxisLabelLength = 48;
    // Marker labels: about 7 units per character of 12 px bold text, and one line of height.
    private const double LabelCharWidth = 7, LabelHeight = 15;

    // AxisLabel names what the values are, e.g. "Konsumi i energjisë Elektrike (MWh)"; it runs up the left edge.
    public static string Build(ForecastOutput output, string? axisLabel = null, ChartColors? colors = null, IReadOnlyList<ChartMarker>? markers = null)
    {
        var history = output.History;
        var forecast = output.Forecast;
        var periods = history.Select(p => p.Period).Concat(forecast.Select(p => p.Period)).ToList();
        var indexOf = periods.Select((p, i) => (p, i)).ToDictionary(x => x.p, x => x.i);
        var lastHistory = history.Count - 1;

        var values = history.Select(p => p.Value)
            .Concat(forecast.SelectMany(p => new[] { p.Lower, p.Upper }))
            .Concat(output.Backtest.Select(p => p.Value))
            .ToList();
        var (min, max, yTicks) = NiceScale(values.Min(), values.Max());

        double X(int index) => Left + index * (Width - Left - Right) / Math.Max(1, periods.Count - 1);
        double Y(double value) => Top + (max - value) / (max - min) * (Height - Top - Bottom);
        string Point(DateTime period, double value) => $"{F(X(indexOf[period]))},{F(Y(value))}";

        var start = $"{F(X(lastHistory))},{F(Y(history[^1].Value))}";
        var historyPoints = string.Join(" ", history.Select(p => Point(p.Period, p.Value)));
        var backtestPoints = string.Join(" ", output.Backtest.Select(p => Point(p.Period, p.Value)));
        var forecastPoints = start + " " + string.Join(" ", forecast.Select(p => Point(p.Period, p.Value)));
        var bandPoints = start + " "
                         + string.Join(" ", forecast.Select(p => Point(p.Period, p.Upper))) + " "
                         + string.Join(" ", forecast.AsEnumerable().Reverse().Select(p => Point(p.Period, p.Lower)));

        var svg = new StringBuilder($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {F(Width)} {F(Height)}\">");

        foreach (var tick in yTicks)
        {
            svg.Append($"<line x1=\"{F(Left)}\" x2=\"{F(Width - Right)}\" y1=\"{F(Y(tick))}\" y2=\"{F(Y(tick))}\" class=\"grid\"")
               .Append(colors is null ? "" : $" stroke=\"{colors.Grid}\" stroke-width=\"1\"").Append(" />");
            Label(svg, Left - 8, Y(tick) + 4, "end", Compact(tick), colors);
        }

        foreach (var i in TickIndexes(periods, output.Frequency))
            Label(svg, X(i), Height - 8, X(i) > Width - Right - 30 ? "end" : "middle", Formatters.Period(periods[i], output.Frequency, shortMonth: true), colors);

        // Without a forecast (a Description over time) only the history line is drawn.
        if (forecast.Count > 0)
        {
            svg.Append($"<polygon points=\"{bandPoints}\" class=\"band\"")
               .Append(colors is null ? "" : $" fill=\"{colors.Forecast}\" fill-opacity=\".15\"").Append(" />");
        }
        Line(svg, historyPoints, "history", colors?.History, null, 2);
        if (forecast.Count > 0)
        {
            Line(svg, backtestPoints, "backtest", colors?.Backtest, "2 3", 2);
            Line(svg, forecastPoints, "forecast", colors?.Forecast, "6 4", 2.5);
            svg.Append($"<line x1=\"{F(X(lastHistory))}\" x2=\"{F(X(lastHistory))}\" y1=\"{F(Top)}\" y2=\"{F(Height - Bottom)}\" class=\"divider\"")
               .Append(colors is null ? "" : $" stroke=\"{colors.Divider}\" stroke-dasharray=\"2 4\"").Append(" />");
        }

        var valueAt = history.Select(p => (p.Period, p.Value)).Concat(forecast.Select(p => (p.Period, p.Value)))
            .GroupBy(p => p.Period).ToDictionary(g => g.Key, g => g.Last().Value);
        var placed = new List<(double X1, double X2, double Y)>();
        foreach (var marker in (markers ?? []).Where(m => indexOf.ContainsKey(m.Period)).OrderBy(m => indexOf[m.Period]))
        {
            var (x, y) = (X(indexOf[marker.Period]), Y(valueAt[marker.Period]));
            svg.Append($"<circle cx=\"{F(x)}\" cy=\"{F(y)}\" r=\"6\" class=\"marker\"")
               .Append(colors is null ? "" : $" fill=\"{colors.Marker}\" stroke=\"#FFFFFF\" stroke-width=\"2\"").Append(" />");

            var anchor = x < Left + 70 ? "start" : x > Width - Right - 70 ? "end" : "middle";
            var text = $"{Formatters.Period(marker.Period, output.Frequency, shortMonth: true)}: {Formatters.Number(valueAt[marker.Period])}";
            var width = text.Length * LabelCharWidth;
            var (x1, x2) = anchor switch { "start" => (x, x + width), "end" => (x - width, x), _ => (x - width / 2, x + width / 2) };
            var labelY = LabelY(x1, x2, y, marker.Below, placed);
            placed.Add((x1, x2, labelY));

            svg.Append($"<text x=\"{F(x)}\" y=\"{F(labelY)}\" text-anchor=\"{anchor}\" class=\"marker-label\"")
               .Append(colors is null ? "" : $" fill=\"{colors.Marker}\" font-size=\"12\" font-weight=\"bold\" font-family=\"Arial\"")
               .Append($">{WebUtility.HtmlEncode(text)}</text>");
        }

        if (!string.IsNullOrWhiteSpace(axisLabel))
        {
            var label = axisLabel.Length <= MaxAxisLabelLength ? axisLabel : axisLabel[..(MaxAxisLabelLength - 1)] + "…";
            var middle = F(Top + (Height - Top - Bottom) / 2);
            svg.Append($"<text x=\"12\" y=\"{middle}\" text-anchor=\"middle\" transform=\"rotate(-90 12 {middle})\" class=\"axis axis-title\"")
               .Append(colors is null ? "" : $" fill=\"{colors.Axis}\" font-size=\"11\" font-family=\"Arial\"")
               .Append($">{WebUtility.HtmlEncode(label)}</text>");
        }

        return svg.Append("</svg>").ToString();
    }

    // Above the dot for highs and below for lows; a label that would cover an earlier one moves a line further out,
    // and to the other side of the dot when the chart edge is in the way.
    private static double LabelY(double x1, double x2, double dotY, bool below, List<(double X1, double X2, double Y)> placed)
    {
        bool Free(double y) => y >= Top + 10 && y <= Height - Bottom
                               && !placed.Any(p => x1 < p.X2 + 4 && p.X1 < x2 + 4 && Math.Abs(p.Y - y) < LabelHeight);

        foreach (var side in below ? new[] { 1, -1 } : [-1, 1])
        {
            for (var step = 0; step < 4; step++)
            {
                var y = side < 0 ? dotY - 12 - step * LabelHeight : dotY + 20 + step * LabelHeight;
                if (Free(y))
                    return y;
            }
        }
        return below ? dotY + 20 : dotY - 12;
    }

    public static IReadOnlyList<ChartMarker> Markers(IReadOnlyList<HighlightedValue> highlighted, Extreme? extreme) =>
        highlighted.Where(h => h.Period is not null).Select(h => new ChartMarker(h.Period!.Value, extreme == Extreme.Lowest)).ToList();

    // Labels on calendar boundaries (every January, or January and July, quarter starts...) with at most about 8 on
    // the axis, so the labelled months follow a pattern instead of every n-th period.
    private static IEnumerable<int> TickIndexes(List<DateTime> periods, TimeFrequency frequency)
    {
        const int maxTicks = 8;
        int[] months = frequency switch
        {
            TimeFrequency.Monthly => [1, 2, 3, 6, 12, 24, 60],
            TimeFrequency.Quarterly => [3, 6, 12, 24, 60],
            TimeFrequency.Yearly => [12, 24, 60, 120],
            _ => []
        };

        // Daily and weekly series: evenly spaced, as there is no natural calendar step for short periods.
        if (months.Length == 0)
        {
            var step = Math.Max(1, (int)Math.Ceiling(periods.Count / (double)maxTicks));
            return Enumerable.Range(0, periods.Count).Where(i => i % step == 0);
        }

        var spanMonths = (periods[^1].Year - periods[0].Year) * 12 + periods[^1].Month - periods[0].Month + 1;
        var every = months.FirstOrDefault(m => spanMonths / m <= maxTicks, months[^1]);
        return Enumerable.Range(0, periods.Count)
            .Where(i => ((periods[i].Year * 12 + periods[i].Month - 1) % every) == 0);
    }

    private static void Line(StringBuilder svg, string points, string css, string? color, string? dash, double width)
    {
        svg.Append($"<polyline points=\"{points}\" class=\"{css}\"");
        if (color is not null)
        {
            svg.Append($" fill=\"none\" stroke=\"{color}\" stroke-width=\"{F(width)}\" stroke-linejoin=\"round\"");
            if (dash is not null)
                svg.Append($" stroke-dasharray=\"{dash}\"");
        }
        svg.Append(" />");
    }

    private static void Label(StringBuilder svg, double x, double y, string anchor, string content, ChartColors? colors)
    {
        svg.Append($"<text x=\"{F(x)}\" y=\"{F(y)}\" text-anchor=\"{anchor}\" class=\"axis\"")
           .Append(colors is null ? "" : $" fill=\"{colors.Axis}\" font-size=\"11\" font-family=\"Arial\"")
           .Append($">{WebUtility.HtmlEncode(content)}</text>");
    }

    // About five round-numbered gridlines covering the data.
    private static (double Min, double Max, List<double> Ticks) NiceScale(double min, double max)
    {
        if (max - min < 1e-9)
        {
            min -= 1;
            max += 1;
        }

        var rough = (max - min) / 4;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var step = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * magnitude).First(s => s >= rough);
        var niceMin = Math.Floor(min / step) * step;
        var niceMax = Math.Ceiling(max / step) * step;

        var ticks = new List<double>();
        for (var tick = niceMin; tick <= niceMax + step / 2; tick += step)
            ticks.Add(tick);
        return (niceMin, niceMax, ticks);
    }

    private static string Compact(double value) => Math.Abs(value) switch
    {
        >= 1_000_000 => $"{value / 1_000_000:0.#} M",
        >= 10_000 => $"{value / 1_000:0.#} K",
        _ => Formatters.Number(value)
    };

    private static string F(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
}
