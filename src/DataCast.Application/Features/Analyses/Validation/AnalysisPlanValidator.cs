using DataCast.Application.Common.Models;
using DataCast.Application.Common.Validation;
using DataCast.Domain.Enums;
using FluentValidation;

namespace DataCast.Application.Features.Analyses.Validation;

public sealed record PlanValidationInput(AnalysisPlan Plan, DatasetProfile Profile);

// Checks a plan against the dataset profile. Stops at the first problem, so the user (or the agent
// on its retry) gets one clear reason.
public sealed class AnalysisPlanValidator : AbstractValidator<PlanValidationInput>
{
    public AnalysisPlanValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.Plan.TaskType)
            .NotEqual(MlTaskType.Forecasting)
            .WithError(AnalysisErrors.ForecastingNotSupported);

        RuleFor(x => x.Profile.RowCount)
            .GreaterThanOrEqualTo(AnalysisPlanRules.MinRows)
            .WithError(AnalysisErrors.TooFewRows);

        RuleFor(x => x)
            .Must(x => Target(x) is not null)
            .WithError(AnalysisErrors.TargetNotFound);

        RuleFor(x => x)
            .Must(x => Target(x) is { IsIdentifier: false, IsConstant: false })
            .WithError(AnalysisErrors.TargetUnusable);

        RuleFor(x => x)
            .Must(x => Target(x)!.DataType == ColumnDataType.Numeric)
            .When(x => x.Plan.TaskType == MlTaskType.Regression)
            .WithError(AnalysisErrors.TargetNotNumeric);

        RuleFor(x => x)
            .Must(x => Target(x)!.DistinctCount == 2)
            .When(x => x.Plan.TaskType == MlTaskType.BinaryClassification)
            .WithError(AnalysisErrors.TargetNotBinary);

        RuleFor(x => x)
            .Must(x => Target(x)!.DistinctCount is >= 3 and <= AnalysisPlanRules.MaxClasses)
            .When(x => x.Plan.TaskType == MlTaskType.MulticlassClassification)
            .WithError(AnalysisErrors.TargetNotMulticlass);

        RuleFor(x => x.Plan.FeatureColumns)
            .NotEmpty()
            .WithError(AnalysisErrors.NoFeatures);

        RuleFor(x => x)
            .Must(x => x.Plan.FeatureColumns.All(f => x.Profile.Columns.Any(c => c.Name == f)))
            .WithError(AnalysisErrors.FeatureNotFound);

        RuleFor(x => x)
            .Must(x => !x.Plan.FeatureColumns.Contains(x.Plan.TargetColumn))
            .WithError(AnalysisErrors.TargetInFeatures);
    }

    private static ColumnProfile? Target(PlanValidationInput input) =>
        input.Profile.Columns.FirstOrDefault(c => c.Name == input.Plan.TargetColumn);
}
