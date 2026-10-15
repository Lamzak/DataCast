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

    // Binary classification: the class treated as "yes" (e.g. Churn = Yes) and the other one.
    public string? PositiveClass { get; init; }
    public string? NegativeClass { get; init; }

    public IReadOnlyList<MetricValue> Metrics { get; init; } = [];

    // A naive model to compare against: majority class or the training mean.
    public IReadOnlyList<MetricValue> BaselineMetrics { get; init; } = [];

    // Permutation importance per original column, as shares that sum to 1.
    public IReadOnlyList<FeatureImportance> FeatureImportance { get; init; } = [];

    // The unit of the predicted amount when the column name or file title names one (e.g. "MWh", "EUR").
    public string? Unit { get; init; }

    // The title rows of the uploaded file, which usually say what the data is and where it comes from.
    public string? Source { get; init; }

    // Every algorithm tried, best first, scored on validation data inside the training rows (not the test rows).
    public IReadOnlyList<AlgorithmTrial> Algorithms { get; init; } = [];

    // Forecasting only.
    public ForecastOutput? Forecast { get; init; }

    // Description only.
    public DescriptionOutput? Description { get; init; }
}

// Figures computed straight from the data for a Description analysis; nothing here is predicted.
public sealed record DescriptionOutput
{
    // How the rows of a period or group become one value: Sum, Mean, Count (rows of a value) or Share (of FocusValue).
    public DescriptionMeasure Measure { get; init; }
    public string? DateColumn { get; init; }
    public TimeFrequency? Frequency { get; init; }
    public string? GroupBy { get; init; }

    // Categorical targets compared across groups: the share of this value per group (e.g. Churn = "Yes").
    public string? FocusValue { get; init; }

    // Numeric targets: the column as a whole, over all rows.
    public ColumnStatistics? Statistics { get; init; }

    // Per period (in time order), per group or per value; the UI and the facts rank them.
    public IReadOnlyList<DescribedValue> Values { get; init; } = [];

    // Period breakdowns finer than a year: the same measure per calendar year.
    public IReadOnlyList<DescribedValue> Years { get; init; } = [];

    public int RowsUsed { get; init; }
}

public enum DescriptionMeasure
{
    Sum,
    Mean,
    Count,
    Share
}

// Label is the period ("2024-03"), group or value; Rows is how many data rows it covers.
public sealed record DescribedValue(string Label, double Value, int Rows, DateTime? Period = null);

public sealed record ColumnStatistics(int Count, double Sum, double Mean, double Median, double Min, double Max);

public sealed record ForecastOutput
{
    public TimeFrequency Frequency { get; init; }
    public int WindowSize { get; init; }
    public int FilledGaps { get; init; }
    public double ConfidenceLevel { get; init; }
    public IReadOnlyList<SeriesPoint> History { get; init; } = [];

    // The model's predictions for the held-out last periods, next to the actual values.
    public IReadOnlyList<ForecastPoint> Backtest { get; init; } = [];

    public IReadOnlyList<ForecastPoint> Forecast { get; init; } = [];
}

public sealed record SeriesPoint(DateTime Period, double Value);

public sealed record ForecastPoint(DateTime Period, double Value, double Lower, double Upper, double? Actual = null);

// Name is a stable key (Accuracy, F1Score, AreaUnderRocCurve, RSquared, ...) that the UI translates.
public sealed record MetricValue(string Name, double Value);

public sealed record FeatureImportance(string Column, double Importance);

// One algorithm's best validation score (Metric is a MetricValue name), how often it ran with different settings,
// and its total time. Window is the SSA window size for forecasts.
public sealed record AlgorithmTrial(string Algorithm, string Metric, double Score, int Runs, double Seconds, int? Window = null);
