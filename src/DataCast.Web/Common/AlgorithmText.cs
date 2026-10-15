using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Web.Resources;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Common;

// Display names for algorithm trials, for the page and the PDF. AutoML trainers keep their ML.NET names.
public static class AlgorithmText
{
    public static string Name(IStringLocalizer<SharedResource> l, AlgorithmTrial algorithm) => algorithm.Algorithm switch
    {
        TimeSeriesRules.SeasonalNaiveMethod => l["Forecast_ModelSeasonalNaive"],
        TimeSeriesRules.SsaMethod => l["Forecast_Model", algorithm.Window ?? 0],
        _ => algorithm.Algorithm
    };

    public static string Seconds(double seconds) => seconds < 0.1 ? "< 0.1 s" : $"{seconds:0.#} s";
}
