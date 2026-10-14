using DataCast.Application.Common.Validation;
using DataCast.Application.Features.Datasets;
using FluentValidation;

namespace DataCast.Application.Features.Analyses.Commands.CreateAnalysis;

public sealed class CreateAnalysisCommandValidator : AbstractValidator<CreateAnalysisCommand>
{
    public CreateAnalysisCommandValidator()
    {
        RuleFor(c => c.DatasetId)
            .NotEmpty()
            .WithError(DatasetErrors.NotFound);

        RuleFor(c => c.Question)
            .Must(q => q is not null && q.Length <= 1000)
            .WithError(AnalysisErrors.QuestionTooLong);

        RuleFor(c => c.Plan)
            .NotNull()
            .WithError(AnalysisErrors.TargetNotFound);
    }
}
