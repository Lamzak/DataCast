using DataCast.Application.Common;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Microsoft.Extensions.Localization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DataCast.Web.Reports;

// A finished analysis as a printable report in the current UI language: summary, metrics against the baseline,
// then the forecast or the factors, and the model details. Uses QuestPDF under its Community licence.
public sealed class AnalysisPdfReport(IStringLocalizer<SharedResource> l)
{
    private const string Primary = "#4F46E5";
    private const string Muted = "#6B7280";
    private const string Border = "#E5E7EB";
    private const string Ink = "#111827";

    private static readonly ChartColors PrintColors = new(
        Grid: "#E5E7EB", Axis: Muted, Divider: "#9CA3AF", History: Primary, Backtest: "#F59E0B", Forecast: "#10B981");

    // Dataset, predicted column and when the analysis ran, so reports of different analyses never share a name.
    public static string FileName(AnalysisDto analysis) =>
        FileNames.Build(".pdf", analysis.CreatedAt, "DataCast", analysis.DatasetName, analysis.TargetColumn);

    public byte[] Generate(AnalysisDto analysis) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(text => text.FontSize(10).FontColor("#111827"));

            page.Header().Element(header => Header(header, analysis));
            page.Content().PaddingVertical(16).Column(column =>
            {
                column.Spacing(18);
                if (analysis.Report is { } report)
                    column.Item().Element(c => Summary(c, report, analysis.TaskType == Domain.Enums.MlTaskType.Description));
                if (analysis.Result is { Description: { } description } described)
                {
                    column.Item().Element(c => Description(c, analysis, described, description));
                }
                else if (analysis.Result is { } result)
                {
                    column.Item().Element(c => Metrics(c, result));
                    if (result.Forecast is { } forecast)
                    {
                        column.Item().Element(c => Forecast(c, analysis, result, forecast));
                        column.Item().Element(c => Details(c, ForecastDetails(result, forecast), ForecastText.EvaluationNote(l, result)));
                    }
                    else
                    {
                        column.Item().Element(c => Importance(c, result));
                        column.Item().Element(c => Details(c, ModelDetails(analysis, result), l["Analysis_EvaluationNote"]));
                    }

                    if (result.Algorithms.Count > 0)
                        column.Item().Element(c => Algorithms(c, result));
                }
            });
            page.Footer().AlignCenter().Text(text =>
            {
                text.DefaultTextStyle(s => s.FontSize(8).FontColor(Muted));
                text.Span($"{l["AppName"]} · {l["Report_Page"]} ");
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        })).GeneratePdf();

    private void Header(IContainer container, AnalysisDto analysis) =>
        container.BorderBottom(1).BorderColor(Border).PaddingBottom(10).Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Text(l["AppName"].Value).FontSize(12).Bold().FontColor(Primary);
                row.AutoItem().Text(l["Report_Generated", Formatters.DateTime(DateTime.UtcNow)].Value).FontSize(8).FontColor(Muted);
            });
            column.Item().PaddingTop(6).Text(analysis.Question).FontSize(17).Bold();
            column.Item().Text($"{l[$"TaskType_{analysis.TaskType}"]} · {analysis.TargetColumn} · {analysis.DatasetName}")
                .FontColor(Muted);
        });

    private void Summary(IContainer container, AnalysisReport report, bool fromData) =>
        container.BorderLeft(3).BorderColor(Primary).PaddingLeft(12).Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(Heading).Text(l["Summary_Title"].Value);
            column.Item().Text(report.Text).LineHeight(1.4f);
            if (report.UnverifiedNumbers.Count > 0)
                column.Item().Text(l["Summary_Unverified", string.Join(", ", report.UnverifiedNumbers)].Value).FontColor("#B45309");
            column.Item().Text(l[fromData ? "Summary_NoteData" : "Summary_Note", report.Model].Value).FontSize(8).FontColor(Muted);
        });

    private void Metrics(IContainer container, TrainingResult result) =>
        container.Column(column =>
        {
            column.Item().Element(Heading).Text(l["Report_Metrics"].Value);
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });
                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text(l["Report_Metric"].Value);
                    header.Cell().Element(HeaderCell).AlignRight().Text(l["Report_Model"].Value);
                    header.Cell().Element(HeaderCell).AlignRight().Text(l["Report_Baseline"].Value);
                });

                foreach (var name in MetricFormatter.HeadlineFor(result))
                {
                    var value = MetricFormatter.Find(result.Metrics, name);
                    var baseline = MetricFormatter.Find(result.BaselineMetrics, name);
                    var better = value is { } v && baseline is { } b && MetricFormatter.IsBetter(name, v, b);

                    table.Cell().Element(Cell).Text(l[$"Metric_{name}"].Value);
                    table.Cell().Element(Cell).AlignRight().Text(value is { } m ? MetricFormatter.Format(name, m) : "-")
                        .Bold().FontColor(better ? "#047857" : "#111827");
                    table.Cell().Element(Cell).AlignRight().Text(baseline is { } n ? MetricFormatter.Format(name, n) : "-").FontColor(Muted);
                }
            });
        });

    private void Forecast(IContainer container, AnalysisDto analysis, TrainingResult result, ForecastOutput forecast) =>
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(Heading).Text(l["Forecast_TitleFor", analysis.TargetColumn ?? string.Empty].Value);
            column.Item().Text(l["Forecast_ChartHint", result.TestRows].Value).FontSize(8).FontColor(Muted);
            column.Item().Svg(SvgImage.FromText(ForecastChartSvg.Build(forecast, ForecastText.AxisLabel(analysis.TargetColumn, result.Unit), PrintColors,
                ForecastChartSvg.Markers(AnalysisHighlights.Of(analysis.Plan, result), analysis.Plan?.Highlight))));
            if (result.Source is not null)
                column.Item().Text(l["Forecast_Source", result.Source].Value).FontSize(8).FontColor(Muted);
            column.Item().Text(text =>
            {
                text.DefaultTextStyle(s => s.FontSize(8).FontColor(Muted));
                text.Span("— ").FontColor(PrintColors.History).Bold();
                text.Span($"{l["Forecast_History"]}    ");
                text.Span("- - ").FontColor(PrintColors.Backtest).Bold();
                text.Span($"{l["Forecast_Backtest"]}    ");
                text.Span("— ").FontColor(PrintColors.Forecast).Bold();
                text.Span($"{l["Forecast_Forecast"]} ({l["Forecast_Range", forecast.ConfidenceLevel.ToString("P0")]})");
            });

            column.Item().PaddingTop(8).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });
                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text(l["Forecast_Period"].Value);
                    header.Cell().Element(HeaderCell).AlignRight().Text(l["Forecast_Value"].Value);
                    header.Cell().Element(HeaderCell).AlignRight().Text(l["Forecast_Lower"].Value);
                    header.Cell().Element(HeaderCell).AlignRight().Text(l["Forecast_Upper"].Value);
                });

                foreach (var point in forecast.Forecast)
                {
                    table.Cell().Element(Cell).Text(Formatters.Period(point.Period, forecast.Frequency));
                    table.Cell().Element(Cell).AlignRight().Text(Formatters.Number(point.Value)).Bold();
                    table.Cell().Element(Cell).AlignRight().Text(Formatters.Number(point.Lower)).FontColor(Muted);
                    table.Cell().Element(Cell).AlignRight().Text(Formatters.Number(point.Upper)).FontColor(Muted);
                }
            });
        });

    private void Importance(IContainer container, TrainingResult result) =>
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(Heading).Text(l["Analysis_Importance"].Value);
            column.Item().Text(l["Analysis_ImportanceHint"].Value).FontSize(8).FontColor(Muted);

            foreach (var feature in result.FeatureImportance.Take(10))
            {
                // RelativeItem needs a positive size, so a zero share keeps a sliver of width.
                var share = (float)Math.Clamp(feature.Importance, 0.001, 0.999);
                column.Item().Row(row =>
                {
                    row.ConstantItem(170).Text(feature.Column).ClampLines(1);
                    row.RelativeItem().PaddingTop(3).PaddingHorizontal(8).Height(7).Row(bar =>
                    {
                        bar.RelativeItem(share).Background(Primary);
                        bar.RelativeItem(1 - share).Background("#EEF2FF");
                    });
                    row.ConstantItem(40).AlignRight().Text(feature.Importance.ToString("P0")).Bold();
                });
            }
        });

    private void Details(IContainer container, IEnumerable<(string Label, string Value)> rows, string note) =>
        container.Column(column =>
        {
            column.Spacing(4);
            column.Item().Element(Heading).Text(l["Analysis_ModelDetails"].Value);
            foreach (var (label, value) in rows)
            {
                column.Item().BorderBottom(1).BorderColor(Border).PaddingVertical(3).Row(row =>
                {
                    row.RelativeItem().Text(label).FontColor(Muted);
                    row.RelativeItem().Text(value);
                });
            }
            column.Item().PaddingTop(4).Text(note).FontSize(8).FontColor(Muted);
        });

    // Figures straight from the data: summary, the chart or ranked list, the highest and lowest, and the years.
    private void Description(IContainer container, AnalysisDto analysis, TrainingResult result, DescriptionOutput output) =>
        container.Column(column =>
        {
            column.Spacing(8);
            var target = analysis.TargetColumn ?? string.Empty;
            var marked = AnalysisHighlights.Of(analysis.Plan, result);
            column.Item().Element(Heading).Text(DescriptionText.Title(l, output, target));
            column.Item().Text(l["Describe_Note"].Value).FontSize(8).FontColor(Muted);

            if (output.Statistics is { } s)
            {
                (string Label, string Value)[] stats =
                [
                    (l["Describe_Total"], DescriptionText.WithUnit(Formatters.Number(s.Sum), result.Unit)),
                    (l["Describe_Average"], DescriptionText.WithUnit(Formatters.Number(s.Mean), result.Unit)),
                    (l["Describe_Lowest"], DescriptionText.WithUnit(Formatters.Number(s.Min), result.Unit)),
                    (l["Describe_Highest"], DescriptionText.WithUnit(Formatters.Number(s.Max), result.Unit)),
                    (l["Describe_Rows"], output.RowsUsed.ToString("N0"))
                ];
                foreach (var (label, value) in stats)
                {
                    column.Item().BorderBottom(1).BorderColor(Border).PaddingVertical(3).Row(row =>
                    {
                        row.RelativeItem().Text(label).FontColor(Muted);
                        row.RelativeItem().Text(value);
                    });
                }
            }

            if (DescriptionText.IsOverTime(output))
            {
                column.Item().Svg(SvgImage.FromText(ForecastChartSvg.Build(DescriptionText.History(output), ForecastText.AxisLabel(target, result.Unit), PrintColors,
                    ForecastChartSvg.Markers(marked, analysis.Plan?.Highlight))));
                column.Item().Element(c => ValueTable(c, l["Describe_Top"], output, output.Values.OrderByDescending(v => v.Value).Take(DescriptionText.TopCount), result.Unit));
                column.Item().Element(c => ValueTable(c, l["Describe_Bottom"], output, output.Values.OrderBy(v => v.Value).Take(DescriptionText.TopCount), result.Unit));
                if (output.Years.Count > 1)
                    column.Item().Element(c => ValueTable(c, l["Describe_Years"], output, output.Years, result.Unit));
            }
            else
            {
                var shown = output.Values.Take(DescriptionText.MaxBars).Union(output.Values.Where(v => marked.Any(m => m.Label == v.Label)));
                column.Item().Element(c => ValueTable(c, null, output, shown, result.Unit, marked));
            }

            if (result.Source is not null)
                column.Item().Text(l["Forecast_Source", result.Source].Value).FontSize(8).FontColor(Muted);
        });

    // Rows the question asked about are printed in the marker colour.
    private void ValueTable(IContainer container, string? title, DescriptionOutput output, IEnumerable<DescribedValue> values, string? unit,
        IReadOnlyList<HighlightedValue>? marked = null) =>
        container.Column(column =>
        {
            if (title is not null)
                column.Item().PaddingTop(4).Text(title).SemiBold();
            foreach (var value in values)
            {
                column.Item().BorderBottom(1).BorderColor(Border).PaddingVertical(3).Row(row =>
                {
                    var color = marked?.Any(m => m.Label == value.Label) == true ? PrintColors.Marker : Ink;
                    row.RelativeItem().Text(DescriptionText.Label(output, value)).FontColor(color);
                    row.ConstantItem(150).AlignRight().Text(DescriptionText.Value(output, value, unit)).Bold().FontColor(color);
                });
            }
        });

    private void Algorithms(IContainer container, TrainingResult result) =>
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(Heading).Text(l["Algorithms_Title"].Value);
            column.Item().Text(l["Algorithms_Hint"].Value).FontSize(8).FontColor(Muted);
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(4);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                });
                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text(l["Algorithms_Algorithm"].Value);
                    header.Cell().Element(HeaderCell).AlignRight().Text(l["Algorithms_Score", l[$"Metric_{result.Algorithms[0].Metric}"]].Value);
                    header.Cell().Element(HeaderCell).AlignRight().Text(l["Algorithms_Runs"].Value);
                    header.Cell().Element(HeaderCell).AlignRight().Text(l["Algorithms_Time"].Value);
                });

                foreach (var algorithm in result.Algorithms)
                {
                    var chosen = algorithm.Algorithm == result.BestTrainer;
                    table.Cell().Element(Cell).Text(text =>
                    {
                        var name = text.Span(AlgorithmText.Name(l, algorithm));
                        if (!chosen)
                            return;
                        name.SemiBold();
                        text.Span($"  {l["Algorithms_Selected"]}").FontSize(8).FontColor(Primary);
                    });
                    table.Cell().Element(Cell).AlignRight().Text(MetricFormatter.Format(algorithm.Metric, algorithm.Score));
                    table.Cell().Element(Cell).AlignRight().Text(algorithm.Runs.ToString());
                    table.Cell().Element(Cell).AlignRight().Text(AlgorithmText.Seconds(algorithm.Seconds)).FontColor(Muted);
                }
            });
        });

    private IEnumerable<(string, string)> ModelDetails(AnalysisDto analysis, TrainingResult result)
    {
        yield return (l["Analysis_BestModel"], result.BestTrainer);
        yield return (l["Analysis_ModelsTriedLabel"], result.ModelsTried.ToString());
        yield return (l["Analysis_TrainingTime"], l["Analysis_Seconds", result.TrainingSeconds]);
        yield return (l["Analysis_TrainRows"], result.TrainRows.ToString("N0"));
        yield return (l["Analysis_TestRows"], result.TestRows.ToString("N0"));
        if (result.PositiveClass is not null)
            yield return (l["Analysis_PositiveClass"], $"{analysis.TargetColumn} = {result.PositiveClass}");
    }

    private IEnumerable<(string, string)> ForecastDetails(TrainingResult result, ForecastOutput forecast)
    {
        yield return (l["Analysis_BestModel"], ForecastText.Model(l, result));
        yield return (l["Analysis_Frequency"], l[$"Period_{forecast.Frequency}"]);
        yield return (l["Forecast_HistoryPeriods"], forecast.History.Count.ToString("N0"));
        yield return (l["Forecast_TestPeriods"], result.TestRows.ToString());
        yield return (l["Forecast_FilledGaps"], forecast.FilledGaps.ToString());
        yield return (l["Analysis_TrainingTime"], l["Analysis_Seconds", result.TrainingSeconds]);
    }

    private static IContainer Heading(IContainer container) =>
        container.PaddingBottom(2).DefaultTextStyle(s => s.FontSize(12).SemiBold());

    private static IContainer HeaderCell(IContainer container) =>
        container.BorderBottom(1).BorderColor("#9CA3AF").PaddingVertical(4).DefaultTextStyle(s => s.FontColor(Muted).SemiBold());

    private static IContainer Cell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Border).PaddingVertical(4);
}
