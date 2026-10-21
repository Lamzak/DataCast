using DataCast.Domain.Enums;

namespace DataCast.Application.Common.Models;

// What to train. Filled in by the user (Advanced) now, and by the AI agent later; always validated
// against the dataset profile before anything runs.
public sealed record AnalysisPlan
{
    public MlTaskType TaskType { get; init; }
    public string TargetColumn { get; init; } = string.Empty;
    public IReadOnlyList<string> FeatureColumns { get; init; } = [];

    // Forecasting only: rows are combined per period, then the next Horizon periods are forecast.
    public string? DateColumn { get; init; }
    public TimeFrequency? Frequency { get; init; }
    public SeriesAggregation Aggregation { get; init; } = SeriesAggregation.Sum;
    public int? Horizon { get; init; }

    // Description only: compare the target across the values of this column (e.g. house price by "ocean_proximity").
    // DateColumn breaks it down by period instead; with neither, the whole column is described.
    public string? GroupBy { get; init; }

    // Description by period or group, and Forecasting: the question asks for the highest or lowest one to three
    // ("which month was highest"); C# picks them, the facts name them and the chart marks them.
    public Extreme? Highlight { get; init; }
    public int? HighlightCount { get; init; }

    // With Highlight: the period the question limits the answer to ("the 3 highest months of 2027"), first and last
    // day inclusive; null means every period.
    public DateTime? HighlightFrom { get; init; }
    public DateTime? HighlightTo { get; init; }

    // The agent's explanation of why it chose this plan.
    public string? Reasoning { get; init; }

    // How many LLM calls the agent needed (2 = one retry after validation); null for plans made by hand.
    public int? AgentAttempts { get; init; }

    // UI language when the plan was confirmed ("sq" or "en"); the report is written in it.
    public string Language { get; init; } = "sq";
}

public enum Extreme
{
    Highest,
    Lowest
}

// How rows in the same period become one value: totals for transactions, averages for prices or rates.
public enum SeriesAggregation
{
    Sum,
    Mean
}
