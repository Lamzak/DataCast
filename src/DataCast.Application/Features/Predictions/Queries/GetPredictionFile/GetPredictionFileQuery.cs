using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Common;
using DataCast.Application.Features.Predictions.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Predictions.Queries.GetPredictionFile;

// The scored file (Excel; CSV for predictions made before), named after the upload and when it was scored.
public sealed record GetPredictionFileQuery(Guid Id) : IQuery<Result<FileDto>>;

public sealed class GetPredictionFileQueryHandler(IBaseRepository<Prediction> repository, IFileStorage storage)
    : IQueryHandler<GetPredictionFileQuery, Result<FileDto>>
{
    public async ValueTask<Result<FileDto>> Handle(GetPredictionFileQuery query, CancellationToken cancellationToken)
    {
        var prediction = await repository.FirstOrDefaultAsync(
            p => p.Id == query.Id, p => new { p.FileName, p.ResultPath, p.CreatedAt }, cancellationToken);
        if (prediction is null || !storage.Exists(prediction.ResultPath))
            return PredictionErrors.NotFound;

        await using var stream = storage.OpenRead(prediction.ResultPath);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);

        var name = FileNames.Build(Path.GetExtension(prediction.ResultPath), prediction.CreatedAt, Path.GetFileNameWithoutExtension(prediction.FileName), "parashikime");
        return new FileDto(name, buffer.ToArray());
    }
}
