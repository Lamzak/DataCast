using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Common.Serialization;
using DataCast.Application.Features.Datasets.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Datasets.Queries.GetDatasetProfile;

public sealed record GetDatasetProfileQuery(Guid Id) : IQuery<Result<DatasetProfileDto>>;

public sealed class GetDatasetProfileQueryHandler(IBaseRepository<Dataset> repository)
    : IQueryHandler<GetDatasetProfileQuery, Result<DatasetProfileDto>>
{
    public async ValueTask<Result<DatasetProfileDto>> Handle(GetDatasetProfileQuery query, CancellationToken cancellationToken)
    {
        var row = await repository.FirstOrDefaultAsync(
            d => d.Id == query.Id,
            d => new { d.Id, d.Name, d.OriginalFileName, d.FileSizeBytes, d.CreatedAt, d.Format, d.Profile },
            cancellationToken);

        if (row is null)
            return DatasetErrors.NotFound;

        var profile = JsonDefaults.Deserialize<DatasetProfile>(row.Profile);
        if (profile is null)
            return DatasetErrors.ProfileMissing;

        var format = JsonDefaults.Deserialize<FileFormat>(row.Format) ?? new FileFormat();

        return new DatasetProfileDto(row.Id, row.Name, row.OriginalFileName, row.FileSizeBytes, row.CreatedAt, format, profile);
    }
}
