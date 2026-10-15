using DataCast.Application.Common.Models;
using DataCast.Domain.Enums;

namespace DataCast.Application.Features.Analyses;

// Shared defaults for building a plan: used by the Advanced form now and as the agent's fallback later.
public static class AnalysisPlanRules
{
    public const int MinRows = 30;
    public const int MaxClasses = 100;
    private const double MaxFeatureMissingRatio = 0.5;

    public static MlTaskType? SuggestTaskType(ColumnProfile target) => target switch
    {
        { IsIdentifier: true } or { IsConstant: true } => null,
        { DataType: ColumnDataType.Boolean } or { DistinctCount: 2 } => MlTaskType.BinaryClassification,
        { DataType: ColumnDataType.Numeric } => MlTaskType.Regression,
        { DataType: ColumnDataType.Categorical, DistinctCount: >= 3 and <= MaxClasses } => MlTaskType.MulticlassClassification,
        _ => null
    };

    // With a date column, an amount is usually a question about the future: forecast it over time.
    public static MlTaskType? SuggestTaskType(ColumnProfile target, DatasetProfile profile)
    {
        var task = SuggestTaskType(target);
        return task == MlTaskType.Regression && SuggestDateColumn(profile) is not null ? MlTaskType.Forecasting : task;
    }

    public static bool CanBeTarget(ColumnProfile column) => SuggestTaskType(column) is not null;

    // A column to compare by in a Description: a handful of categories, not an identifier or free text.
    public static bool CanGroupBy(ColumnProfile column) =>
        !column.IsIdentifier && column.DataType != ColumnDataType.DateTime && column.DistinctCount is >= 2 and <= MaxClasses;

    // Whether the column's values allow the task; AnalysisPlanValidator rejects the same cases with specific errors.
    public static bool TaskFits(MlTaskType task, ColumnProfile target) => task switch
    {
        MlTaskType.Regression or MlTaskType.Forecasting => target.DataType == ColumnDataType.Numeric,
        MlTaskType.BinaryClassification => target.DistinctCount == 2,
        MlTaskType.MulticlassClassification => target.DistinctCount is >= 3 and <= MaxClasses,
        MlTaskType.Description => true,
        _ => false
    };

    public static IEnumerable<ColumnProfile> DateColumns(DatasetProfile profile) =>
        profile.Columns.Where(c => c is { DataType: ColumnDataType.DateTime, Date: not null });

    public static ColumnProfile? SuggestDateColumn(DatasetProfile profile) => DateColumns(profile).FirstOrDefault();

    // Every usable column except the target: no identifiers, constant or mostly empty columns.
    public static List<string> SuggestFeatures(DatasetProfile profile, string target) =>
        profile.Columns
            .Where(c => c.Name != target && IsUsableFeature(c))
            .Select(c => c.Name)
            .ToList();

    // Dates are not inputs: a model fed the raw date only memorizes past periods ("Data 100% important") and
    // says nothing about new ones. Values over time are forecast instead.
    public static bool IsUsableFeature(ColumnProfile column) =>
        !column.IsIdentifier && !column.IsConstant && column.MissingRatio < MaxFeatureMissingRatio
        && column.DataType != ColumnDataType.DateTime;
}
