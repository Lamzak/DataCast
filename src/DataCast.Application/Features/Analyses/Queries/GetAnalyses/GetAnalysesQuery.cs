using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Paging;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Analyses.Queries.GetAnalyses;

public sealed record GetAnalysesQuery(PageRequest Page, AnalysisSection Section) : IQuery<Result<PagedResult<AnalysisListItemDto>>>;

// Sort and filter keys the analyses grid uses.
public static class AnalysisColumns
{
    public const string Question = "question";
    public const string Dataset = "dataset";
    public const string TaskType = "taskType";
    public const string Status = "status";
    public const string Created = "created";

    public static readonly ListDefinition<Analysis> List = new ListDefinition<Analysis>(Created)
        .SortBy(Question, a => a.Question)
        .SortBy(Dataset, a => a.Dataset.Name)
        .SortBy(TaskType, a => a.TaskType)
        .SortBy(Status, a => a.Status)
        .SortBy(Created, a => a.CreatedAt)
        .SearchIn(a => a.Question)
        .SearchIn(a => a.Dataset.Name)
        .SearchIn(a => a.TargetColumn)
        .FilterBy(Status, a => a.Status)
        .FilterBy(TaskType, a => a.TaskType)
        .FilterBy(Dataset, a => a.Dataset.Name);
}

public sealed class GetAnalysesQueryHandler(IBaseRepository<Analysis> repository)
    : IQueryHandler<GetAnalysesQuery, Result<PagedResult<AnalysisListItemDto>>>
{
    public async ValueTask<Result<PagedResult<AnalysisListItemDto>>> Handle(GetAnalysesQuery query, CancellationToken cancellationToken) =>
        await repository.PageAsync(
            query.Page,
            AnalysisColumns.List,
            a => new AnalysisListItemDto(a.Id, a.DatasetId, a.Dataset.Name, a.Question, a.TaskType, a.TargetColumn, a.Status, a.CreatedAt),
            AnalysisSections.In(query.Section),
            cancellationToken);
}
