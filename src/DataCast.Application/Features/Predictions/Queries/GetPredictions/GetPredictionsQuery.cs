using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Predictions.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Predictions.Queries.GetPredictions;

public sealed record GetPredictionsQuery : IQuery<Result<List<PredictionListItemDto>>>;

public sealed class GetPredictionsQueryHandler(IBaseRepository<Prediction> repository)
    : IQueryHandler<GetPredictionsQuery, Result<List<PredictionListItemDto>>>
{
    public async ValueTask<Result<List<PredictionListItemDto>>> Handle(GetPredictionsQuery query, CancellationToken cancellationToken)
    {
        var predictions = await repository.ListAsync(
            p => new PredictionListItemDto(p.Id, p.AnalysisId, p.Analysis.Question, p.FileName, p.RowCount, p.CreatedAt),
            orderBy: q => q.OrderByDescending(p => p.CreatedAt),
            cancellationToken: cancellationToken);

        return predictions;
    }
}
