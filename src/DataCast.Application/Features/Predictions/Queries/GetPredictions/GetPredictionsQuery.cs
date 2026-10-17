using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Paging;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Predictions.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Predictions.Queries.GetPredictions;

// The scored files of one model.
public sealed record GetPredictionsQuery(PageRequest Page, Guid AnalysisId) : IQuery<Result<PagedResult<PredictionListItemDto>>>;

public static class PredictionColumns
{
    public const string File = "file";
    public const string Analysis = "analysis";
    public const string Rows = "rows";
    public const string Created = "created";

    public static readonly ListDefinition<Prediction> List = new ListDefinition<Prediction>(Created)
        .SortBy(File, p => p.FileName)
        .SortBy(Analysis, p => p.Analysis.Question)
        .SortBy(Rows, p => p.RowCount)
        .SortBy(Created, p => p.CreatedAt)
        .SearchIn(p => p.FileName)
        .SearchIn(p => p.Analysis.Question)
        .FilterBy(Analysis, p => p.Analysis.Question);
}

public sealed class GetPredictionsQueryHandler(IBaseRepository<Prediction> repository)
    : IQueryHandler<GetPredictionsQuery, Result<PagedResult<PredictionListItemDto>>>
{
    public async ValueTask<Result<PagedResult<PredictionListItemDto>>> Handle(GetPredictionsQuery query, CancellationToken cancellationToken) =>
        await repository.PageAsync(
            query.Page,
            PredictionColumns.List,
            p => new PredictionListItemDto(p.Id, p.AnalysisId, p.Analysis.Question, p.FileName, p.RowCount, p.CreatedAt),
            p => p.AnalysisId == query.AnalysisId,
            cancellationToken);
}
