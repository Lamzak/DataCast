using DataCast.Application.Common.Models;
using DataCast.Web.Resources;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Common;

// Labels and formatting for Description results, shared by the page and the PDF.
public static class DescriptionText
{
    public const int TopCount = 5;
    public const int MaxBars = 30;

    public static string Value(DescriptionOutput output, DescribedValue value, string? unit) => output.Measure switch
    {
        DescriptionMeasure.Share => value.Value.ToString("P1"),
        DescriptionMeasure.Count => $"{value.Value:N0} ({value.Value / output.RowsUsed:P0})",
        _ => WithUnit(Formatters.Number(value.Value), unit)
    };

    public static string WithUnit(string number, string? unit) => unit is null ? number : $"{number} {unit}";

    // Periods as "March 2024", groups and values as they are in the data.
    public static string Label(DescriptionOutput output, DescribedValue value) =>
        value.Period is { } period && output.Frequency is { } frequency && output.DateColumn is not null
            ? Formatters.Period(period, frequency)
            : value.Label;

    public static string Title(IStringLocalizer<SharedResource> l, DescriptionOutput output, string target) => output.Measure switch
    {
        DescriptionMeasure.Count => l["Describe_ValuesOf", target],
        DescriptionMeasure.Share => l["Describe_ShareBy", target, output.FocusValue ?? string.Empty, output.GroupBy ?? output.DateColumn ?? string.Empty],
        _ when output.GroupBy is { } group => l["Describe_ByGroup", l[$"Describe_Measure_{output.Measure}"], target, group],
        _ when output.DateColumn is not null => l["Describe_ByPeriod", l[$"Describe_Measure_{output.Measure}"], target],
        _ => l["Describe_Overall", target]
    };

    // Period values as a series for the chart (history only, no forecast).
    public static ForecastOutput History(DescriptionOutput output) => new()
    {
        Frequency = output.Frequency ?? TimeFrequency.Monthly,
        History = output.Values.Where(v => v.Period is not null).Select(v => new SeriesPoint(v.Period!.Value, v.Value)).ToList()
    };

    public static bool IsOverTime(DescriptionOutput output) => output.DateColumn is not null && output.Values.Count > 1;
}
