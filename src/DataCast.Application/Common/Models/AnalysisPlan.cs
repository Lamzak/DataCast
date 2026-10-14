using DataCast.Domain.Enums;

namespace DataCast.Application.Common.Models;

// What to train. Filled in by the user (Advanced) now, and by the AI agent later; always validated
// against the dataset profile before anything runs.
public sealed record AnalysisPlan
{
    public MlTaskType TaskType { get; init; }
    public string TargetColumn { get; init; } = string.Empty;
    public IReadOnlyList<string> FeatureColumns { get; init; } = [];

    // Forecasting only.
    public string? DateColumn { get; init; }
    public int? Horizon { get; init; }

    // The agent's explanation of why it chose this plan.
    public string? Reasoning { get; init; }
}
