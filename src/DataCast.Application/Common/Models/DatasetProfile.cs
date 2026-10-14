using DataCast.Domain.Enums;

namespace DataCast.Application.Common.Models;

// Summary statistics only; this is what the LLM may see, never the raw rows.
public sealed record DatasetProfile
{
    public int RowCount { get; init; }
    public int ColumnCount { get; init; }
    public int MissingCells { get; init; }
    public int DuplicateRows { get; init; }
    public double QualityScore { get; init; }
    public IReadOnlyList<ColumnProfile> Columns { get; init; } = [];
    public IReadOnlyList<CorrelationPair> Correlations { get; init; } = [];
    public IReadOnlyList<QualityIssue> Issues { get; init; } = [];
}

public sealed record ColumnProfile
{
    public required string Name { get; init; }
    public int Ordinal { get; init; }
    public ColumnDataType DataType { get; init; }
    public int MissingCount { get; init; }
    public double MissingRatio { get; init; }
    public int InvalidCount { get; init; }
    public int DistinctCount { get; init; }
    public bool IsIdentifier { get; init; }
    public bool IsConstant { get; init; }
    public NumericSummary? Numeric { get; init; }
    public DateSummary? Date { get; init; }
    public IReadOnlyList<ValueCount>? TopValues { get; init; }
}

public sealed record NumericSummary(
    double Min,
    double Max,
    double Mean,
    double StdDev,
    double Median,
    double Q1,
    double Q3,
    int OutlierCount,
    bool IsInteger);

public sealed record DateSummary(
    DateTime Min,
    DateTime Max,
    string Format,
    TimeFrequency Frequency,
    int PeriodCount,
    int GapCount);

public enum TimeFrequency
{
    Irregular,
    Daily,
    Weekly,
    Monthly,
    Quarterly,
    Yearly
}

public sealed record ValueCount(string Value, int Count);

public sealed record CorrelationPair(string ColumnA, string ColumnB, double Coefficient);

public enum QualityIssueType
{
    HighMissing,
    ConstantColumn,
    IdentifierColumn,
    Outliers,
    InvalidValues,
    DuplicateRows
}

// Value is the ratio or count behind the issue; the UI turns the type into localized text.
public sealed record QualityIssue(QualityIssueType Type, string? Column, double Value);
