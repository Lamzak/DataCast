using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Datasets.Queries.GetDatasetFile;

// The file exactly as it was uploaded, under its original name.
public sealed record GetDatasetFileQuery(Guid Id) : IQuery<Result<FileDto>>;

public sealed class GetDatasetFileQueryHandler(IBaseRepository<Dataset> repository, IFileStorage storage)
    : IQueryHandler<GetDatasetFileQuery, Result<FileDto>>
{
    public async ValueTask<Result<FileDto>> Handle(GetDatasetFileQuery query, CancellationToken cancellationToken)
    {
        var dataset = await repository.FirstOrDefaultAsync(
            d => d.Id == query.Id, d => new { d.OriginalFileName, d.StoragePath }, cancellationToken);
        if (dataset is null || !storage.Exists(dataset.StoragePath))
            return DatasetErrors.NotFound;

        await using var stream = storage.OpenRead(dataset.StoragePath);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        return new FileDto(dataset.OriginalFileName, buffer.ToArray());
    }
}
