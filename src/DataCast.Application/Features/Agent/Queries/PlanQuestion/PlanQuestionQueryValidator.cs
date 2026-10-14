using DataCast.Application.Common.Validation;
using DataCast.Application.Features.Analyses;
using FluentValidation;

namespace DataCast.Application.Features.Agent.Queries.PlanQuestion;

public sealed class PlanQuestionQueryValidator : AbstractValidator<PlanQuestionQuery>
{
    public PlanQuestionQueryValidator()
    {
        RuleFor(q => q.Question)
            .Must(q => !string.IsNullOrWhiteSpace(q))
            .WithError(AgentErrors.QuestionRequired);

        RuleFor(q => q.Question)
            .Must(q => q is null || q.Length <= 1000)
            .WithError(AnalysisErrors.QuestionTooLong);
    }
}
