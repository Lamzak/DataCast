using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Analyses.Queries.GetAnalyses;

public sealed record GetAnalysesQuery(Guid? DatasetId = null) : IQuery<Result<List<AnalysisListItemDto>>>;

public sealed class GetAnalysesQueryHandler(IBaseRepository<Analysis> repository)
    : IQueryHandler<GetAnalysesQuery, Result<List<AnalysisListItemDto>>>
{
    public async ValueTask<Result<List<AnalysisListItemDto>>> Handle(GetAnalysesQuery query, CancellationToken cancellationToken)
    {
        var analyses = await repository.ListAsync(
            a => new AnalysisListItemDto(a.Id, a.DatasetId, a.Dataset.Name, a.Question, a.TaskType, a.TargetColumn, a.Status, a.CreatedAt),
            query.DatasetId is { } datasetId ? a => a.DatasetId == datasetId : null,
            q => q.OrderByDescending(a => a.CreatedAt),
            cancellationToken);

        return analyses;
    }
}
