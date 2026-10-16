using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Datasets;
using DataCast.Application.Features.Predictions.Dtos;
using Mediator;

namespace DataCast.Application.Features.Predictions.Commands.Predict;

// Scores an uploaded file with a finished analysis' model. Column names for the added columns come from the UI language.
public sealed record PredictCommand(
    Guid AnalysisId,
    string FileName,
    long FileSize,
    Stream Content,
    string PredictionColumn,
    string ProbabilityColumn) : ICommand<Result<PredictionResultDto>>;

public sealed class PredictCommandHandler(PredictionScorer scorer, IFileStorage storage, ITabularFileReader reader)
    : ICommandHandler<PredictCommand, Result<PredictionResultDto>>
{
    public async ValueTask<Result<PredictionResultDto>> Handle(PredictCommand command, CancellationToken cancellationToken)
    {
        var model = await scorer.LoadAsync(command.AnalysisId, cancellationToken);
        if (model.IsFailure)
            return Result<PredictionResultDto>.Failure(model.Errors);

        // The upload is read with the same format detection as datasets, then thrown away.
        var key = await storage.SaveAsync(command.Content, DatasetFileRules.StagingFolder,
            Path.GetExtension(command.FileName).ToLowerInvariant(), cancellationToken);
        try
        {
            var inspection = await reader.InspectAsync(key, cancellationToken);
            if (inspection.IsFailure)
                return Result<PredictionResultDto>.Failure(inspection.Errors);

            var format = inspection.Value.Format;
            var data = await reader.ReadAsync(key, format, cancellationToken: cancellationToken);
            if (data.IsFailure)
                return Result<PredictionResultDto>.Failure(data.Errors);

            return await scorer.ScoreAsync(model.Value, data.Value, format, command.FileName,
                command.PredictionColumn, command.ProbabilityColumn, cancellationToken);
        }
        finally
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
    }
}
