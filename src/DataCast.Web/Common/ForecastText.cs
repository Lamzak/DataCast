using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Web.Resources;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Common;

// Which forecasting method produced the forecast, for the page and the PDF.
public static class ForecastText
{
    public static bool IsSeasonalNaive(TrainingResult result) => result.BestTrainer == TimeSeriesRules.SeasonalNaiveMethod;

    public static string Model(IStringLocalizer<SharedResource> l, TrainingResult result) =>
        IsSeasonalNaive(result) ? l["Forecast_ModelSeasonalNaive"] : l["Forecast_Model", result.Forecast?.WindowSize ?? 0];

    // The evaluation note, plus why seasonal naive was used when it was.
    public static string EvaluationNote(IStringLocalizer<SharedResource> l, TrainingResult result) =>
        IsSeasonalNaive(result) ? $"{l["Forecast_SeasonalNaiveChosen"]} {l["Forecast_EvaluationNote"]}" : l["Forecast_EvaluationNote"];

    // "Konsumi i energjisë Elektrike (MWh)"; no unit added when the name already has it, e.g. "Shitjet (EUR)".
    public static string? AxisLabel(string? column, string? unit) =>
        unit is null || column?.Contains(unit, StringComparison.OrdinalIgnoreCase) == true ? column : $"{column} ({unit})";
}