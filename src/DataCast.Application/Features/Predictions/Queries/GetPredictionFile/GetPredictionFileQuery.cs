using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Predictions.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Predictions.Queries.GetPredictionFile;

// The scored CSV, named after the uploaded file.
public sealed record GetPredictionFileQuery(Guid Id) : IQuery<Result<PredictionFileDto>>;

public sealed class GetPredictionFileQueryHandler(IBaseRepository<Prediction> repository, IFileStorage storage)
    : IQueryHandler<GetPredictionFileQuery, Result<PredictionFileDto>>
{
    public async ValueTask<Result<PredictionFileDto>> Handle(GetPredictionFileQuery query, CancellationToken cancellationToken)
    {
        var prediction = await repository.FirstOrDefaultAsync(
            p => p.Id == query.Id, p => new { p.FileName, p.ResultPath }, cancellationToken);
        if (prediction is null || !storage.Exists(prediction.ResultPath))
            return PredictionErrors.NotFound;

        await using var stream = storage.OpenRead(prediction.ResultPath);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);

        var name = Path.GetFileNameWithoutExtension(prediction.FileName) + "-parashikime.csv";
        return new PredictionFileDto(name, buffer.ToArray());
    }
}
