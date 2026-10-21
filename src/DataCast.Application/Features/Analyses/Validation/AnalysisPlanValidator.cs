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
            .When(x => x.Plan.TaskType is MlTaskType.Regression or MlTaskType.Forecasting)
            .WithError(AnalysisErrors.TargetNotNumeric);

        RuleFor(x => x)
            .Must(x => Target(x)!.DistinctCount == 2)
            .When(x => x.Plan.TaskType == MlTaskType.BinaryClassification)
            .WithError(AnalysisErrors.TargetNotBinary);

        RuleFor(x => x)
            .Must(x => Target(x)!.DistinctCount is >= 3 and <= AnalysisPlanRules.MaxClasses)
            .When(x => x.Plan.TaskType == MlTaskType.MulticlassClassification)
            .WithError(AnalysisErrors.TargetNotMulticlass);

        When(x => x.Plan.TaskType == MlTaskType.Forecasting, ForecastRules);
        When(x => x.Plan.TaskType == MlTaskType.Description, DescriptionRules);
        When(x => x.Plan.TaskType is not (MlTaskType.Forecasting or MlTaskType.Description), FeatureRules);

        RuleFor(x => x.Plan)
            .Must(p => AnalysisHighlights.Supports(p) && p.HighlightCount is null or (>= 1 and <= AnalysisHighlights.MaxCount)
                       && !(p.HighlightFrom > p.HighlightTo))
            .When(x => x.Plan.Highlight is not null)
            .WithError(AnalysisErrors.HighlightInvalid);

        RuleFor(x => x.Plan)
            .Must(p => p.Highlight is not null)
            .When(x => x.Plan.HighlightFrom is not null || x.Plan.HighlightTo is not null)
            .WithError(AnalysisErrors.HighlightInvalid);
    }

    private void ForecastRules()
    {
        RuleFor(x => x)
            .Must(x => DateColumn(x) is { DataType: ColumnDataType.DateTime, Date: not null })
            .WithError(AnalysisErrors.DateColumnInvalid);

        RuleFor(x => x.Plan.Frequency)
            .Must(f => f is { } frequency && TimeSeriesRules.Frequencies.Contains(frequency))
            .WithError(AnalysisErrors.FrequencyInvalid);

        RuleFor(x => x.Plan.Horizon)
            .Must(h => h is >= 1 and <= TimeSeriesRules.MaxHorizon)
            .WithError(AnalysisErrors.HorizonInvalid);

        RuleFor(x => x)
            .Must(x =>
            {
                var date = DateColumn(x)!.Date!;
                var frequency = x.Plan.Frequency!.Value;
                return TimeSeriesRules.PeriodCount(date.Min, date.Max, frequency) >= TimeSeriesRules.MinPeriods(frequency);
            })
            .WithError(AnalysisErrors.NotEnoughHistory);
    }

    // A description needs no history length or features: only valid columns to break it down by.
    private void DescriptionRules()
    {
        RuleFor(x => x)
            .Must(x => DateColumn(x) is { DataType: ColumnDataType.DateTime, Date: not null })
            .When(x => x.Plan.DateColumn is not null)
            .WithError(AnalysisErrors.DateColumnInvalid);

        RuleFor(x => x.Plan.Frequency)
            .Must(f => f is { } frequency && TimeSeriesRules.Frequencies.Contains(frequency))
            .When(x => x.Plan.DateColumn is not null)
            .WithError(AnalysisErrors.FrequencyInvalid);

        RuleFor(x => x)
            .Must(x => x.Plan.GroupBy != x.Plan.TargetColumn
                       && x.Profile.Columns.FirstOrDefault(c => c.Name == x.Plan.GroupBy) is { } column
                       && AnalysisPlanRules.CanGroupBy(column))
            .When(x => x.Plan.GroupBy is not null)
            .WithError(AnalysisErrors.GroupByInvalid);
    }

    private void FeatureRules()
    {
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

    private static ColumnProfile? DateColumn(PlanValidationInput input) =>
        input.Profile.Columns.FirstOrDefault(c => c.Name == input.Plan.DateColumn);
}
