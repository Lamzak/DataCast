using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Common.Serialization;
using DataCast.Application.Features.Datasets;
using DataCast.Application.Features.Predictions.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Predictions.Commands.ScoreDataset;

// Scores the analysis' own dataset, read with its saved format, so no second upload is needed. The model has seen
// these rows during training, so their results lean towards what really happened; the UI says so.
public sealed record ScoreDatasetCommand(Guid AnalysisId, string PredictionColumn, string ProbabilityColumn)
    : ICommand<Result<PredictionResultDto>>;

public sealed class ScoreDatasetCommandHandler(PredictionScorer scorer, IBaseRepository<Dataset> datasets, ITabularFileReader reader)
    : ICommandHandler<ScoreDatasetCommand, Result<PredictionResultDto>>
{
    public async ValueTask<Result<PredictionResultDto>> Handle(ScoreDatasetCommand command, CancellationToken cancellationToken)
    {
        var model = await scorer.LoadAsync(command.AnalysisId, cancellationToken);
        if (model.IsFailure)
            return Result<PredictionResultDto>.Failure(model.Errors);

        var dataset = await datasets.FirstOrDefaultAsync(
            d => d.Id == model.Value.DatasetId, d => new { d.OriginalFileName, d.StoragePath, d.Format }, cancellationToken);
        if (dataset is null || JsonDefaults.Deserialize<FileFormat>(dataset.Format) is not { } format)
            return DatasetErrors.NotFound;

        var data = await reader.ReadAsync(dataset.StoragePath, format, cancellationToken: cancellationToken);
        if (data.IsFailure)
            return Result<PredictionResultDto>.Failure(data.Errors);

        return await scorer.ScoreAsync(model.Value, data.Value, format, dataset.OriginalFileName,
            command.PredictionColumn, command.ProbabilityColumn, cancellationToken);
    }
}
