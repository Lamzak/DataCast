using DataCast.Application.Common.Models;
using DataCast.Domain.Enums;

namespace DataCast.Web.Common;

// Descriptions live under analyses/, models and forecasts under predictions/.
public static class SectionRoutes
{
    public static string List(AnalysisSection section) => section == AnalysisSection.Describe ? "analyses" : "predictions";

    public static string New(AnalysisSection section) => $"{List(section)}/new";

    public static string Details(Guid id, MlTaskType task) => $"{List(AnalysisSections.Of(task))}/{id}";

    public static string Apply(Guid id) => $"predictions/{id}/apply";
}
