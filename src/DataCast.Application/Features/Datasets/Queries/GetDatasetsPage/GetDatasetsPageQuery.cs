using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Paging;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Datasets.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Datasets.Queries.GetDatasetsPage;

// The datasets grid; GetDatasetsQuery keeps returning the full list for pickers.
public sealed record GetDatasetsPageQuery(PageRequest Page) : IQuery<Result<PagedResult<DatasetListItemDto>>>;

public static class DatasetColumns
{
    public const string Name = "name";
    public const string File = "file";
    public const string Rows = "rows";
    public const string Columns = "columns";
    public const string Quality = "quality";
    public const string Created = "created";

    public static readonly ListDefinition<Dataset> List = new ListDefinition<Dataset>(Created)
        .SortBy(Name, d => d.Name)
        .SortBy(File, d => d.OriginalFileName)
        .SortBy(Rows, d => d.RowCount)
        .SortBy(Columns, d => d.ColumnCount)
        .SortBy(Quality, d => d.QualityScore)
        .SortBy(Created, d => d.CreatedAt)
        .SearchIn(d => d.Name)
        .SearchIn(d => d.OriginalFileName);
}

public sealed class GetDatasetsPageQueryHandler(IBaseRepository<Dataset> repository)
    : IQueryHandler<GetDatasetsPageQuery, Result<PagedResult<DatasetListItemDto>>>
{
    public async ValueTask<Result<PagedResult<DatasetListItemDto>>> Handle(GetDatasetsPageQuery query, CancellationToken cancellationToken) =>
        await repository.PageAsync(
            query.Page,
            DatasetColumns.List,
            d => new DatasetListItemDto(d.Id, d.Name, d.OriginalFileName, d.RowCount, d.ColumnCount, d.QualityScore, d.CreatedAt),
            cancellationToken: cancellationToken);
}
