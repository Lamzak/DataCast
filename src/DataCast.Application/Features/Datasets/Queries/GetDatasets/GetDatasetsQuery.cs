using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Datasets.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Datasets.Queries.GetDatasets;

public sealed record GetDatasetsQuery : IQuery<Result<List<DatasetListItemDto>>>;

public sealed class GetDatasetsQueryHandler(IBaseRepository<Dataset> repository)
    : IQueryHandler<GetDatasetsQuery, Result<List<DatasetListItemDto>>>
{
    public async ValueTask<Result<List<DatasetListItemDto>>> Handle(
        GetDatasetsQuery query,
        CancellationToken cancellationToken)
    {
        var datasets = await repository.ListAsync(
            d => new DatasetListItemDto(d.Id, d.Name, d.OriginalFileName, d.RowCount, d.ColumnCount, d.QualityScore, d.CreatedAt),
            orderBy: q => q.OrderByDescending(d => d.CreatedAt),
            cancellationToken: cancellationToken);

        return datasets;
    }
}
