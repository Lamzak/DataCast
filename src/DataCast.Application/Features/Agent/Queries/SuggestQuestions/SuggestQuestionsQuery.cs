using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Datasets;
using Mediator;

namespace DataCast.Application.Features.Agent.Queries.SuggestQuestions;

public sealed record SuggestQuestionsQuery(Guid DatasetId, AnalysisSection Section, string Language) : IQuery<Result<IReadOnlyList<SuggestedQuestion>>>;

public sealed class SuggestQuestionsQueryHandler(DatasetProfileReader profiles, IAnalysisAgent agent)
    : IQueryHandler<SuggestQuestionsQuery, Result<IReadOnlyList<SuggestedQuestion>>>
{
    public async ValueTask<Result<IReadOnlyList<SuggestedQuestion>>> Handle(SuggestQuestionsQuery query, CancellationToken cancellationToken)
    {
        var dataset = await profiles.GetAsync(query.DatasetId, cancellationToken);
        if (dataset.IsFailure)
            return Result<IReadOnlyList<SuggestedQuestion>>.Failure(dataset.Errors);

        return await agent.SuggestQuestionsAsync(dataset.Value.Description, dataset.Value.Profile, query.Section, query.Language, cancellationToken);
    }
}
