using DataCast.Application.Common.Models;
using DataCast.Domain.Enums;

namespace DataCast.Application.Features.Analyses;

// Period is set for periods (descriptions over time and forecasts); groups only have a label.
public sealed record HighlightedValue(string Label, double Value, DateTime? Period);

// The few periods or groups a question asks for, picked here so the facts, the page and the PDF always agree.
public static class AnalysisHighlights
{
    public const int MaxCount = 3;

    public static bool Supports(AnalysisPlan plan) =>
        plan.TaskType == MlTaskType.Forecasting
        || plan.TaskType == MlTaskType.Description && (plan.DateColumn is not null || plan.GroupBy is not null);

    public static IReadOnlyList<HighlightedValue> Of(AnalysisPlan? plan, TrainingResult? result)
    {
        if (plan?.Highlight is not { } extreme || result is null || !Supports(plan))
            return [];

        var candidates = result.Forecast is { } forecast
            ? forecast.Forecast.Select(p => new HighlightedValue(p.Period.ToString("yyyy-MM-dd"), p.Value, p.Period))
            : result.Description?.Values.Select(v => new HighlightedValue(v.Label, v.Value, v.Period)) ?? [];
        candidates = candidates.Where(v => InWindow(plan, v.Period));

        var ordered = extreme == Extreme.Highest
            ? candidates.OrderByDescending(v => v.Value)
            : candidates.OrderBy(v => v.Value);
        return ordered.Take(Math.Clamp(plan.HighlightCount ?? 1, 1, MaxCount)).ToList();
    }

    // Groups have no period, so a window only narrows periods.
    public static bool InWindow(AnalysisPlan plan, DateTime? period) =>
        period is not { } p || (plan.HighlightFrom is not { } from || p >= from) && (plan.HighlightTo is not { } to || p <= to);
}
