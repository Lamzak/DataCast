using DataCast.Domain.Enums;

namespace DataCast.Application.Common.Models;

// Outcome of a training run, stored as jsonb in Analysis.Metrics. All metrics are measured on held-out test rows.
public sealed record TrainingResult
{
    public MlTaskType TaskType { get; init; }
    public string BestTrainer { get; init; } = string.Empty;
    public int ModelsTried { get; init; }
    public double TrainingSeconds { get; init; }
    public int TrainRows { get; init; }
    public int TestRows { get; init; }

    // Binary classification: the class treated as "yes" (e.g. Churn = Yes).
    public string? PositiveClass { get; init; }

    public IReadOnlyList<MetricValue> Metrics { get; init; } = [];

    // A naive model to compare against: majority class or the training mean.
    public IReadOnlyList<MetricValue> BaselineMetrics { get; init; } = [];

    // Permutation importance per original column, as shares that sum to 1.
    public IReadOnlyList<FeatureImportance> FeatureImportance { get; init; } = [];
}

// Name is a stable key (Accuracy, F1Score, AreaUnderRocCurve, RSquared, ...) that the UI translates.
public sealed record MetricValue(string Name, double Value);

public sealed record FeatureImportance(string Column, double Importance);
