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

    public static bool CanBeTarget(ColumnProfile column) => SuggestTaskType(column) is not null;

    // Every usable column except the target: no identifiers, constant or mostly empty columns.
    public static List<string> SuggestFeatures(DatasetProfile profile, string target) =>
        profile.Columns
            .Where(c => c.Name != target && IsUsableFeature(c))
            .Select(c => c.Name)
            .ToList();

    public static bool IsUsableFeature(ColumnProfile column) =>
        !column.IsIdentifier && !column.IsConstant && column.MissingRatio < MaxFeatureMissingRatio;
}
