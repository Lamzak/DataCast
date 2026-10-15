using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Datasets;
using Mediator;

namespace DataCast.Application.Features.Agent.Queries.PlanQuestion;

// Turns a business question into a validated plan. Nothing runs until the user confirms it (CreateAnalysisCommand).
public sealed record PlanQuestionQuery(Guid DatasetId, string Question, string Language) : IQuery<Result<AgentPlan>>;

public sealed class PlanQuestionQueryHandler(DatasetProfileReader profiles, IAnalysisAgent agent)
    : IQueryHandler<PlanQuestionQuery, Result<AgentPlan>>
{
    public async ValueTask<Result<AgentPlan>> Handle(PlanQuestionQuery query, CancellationToken cancellationToken)
    {
        var dataset = await profiles.GetAsync(query.DatasetId, cancellationToken);
        if (dataset.IsFailure)
            return Result<AgentPlan>.Failure(dataset.Errors);

        return await agent.PlanAsync(dataset.Value.Description, dataset.Value.Profile, query.Question.Trim(), query.Language, cancellationToken);
    }
}
