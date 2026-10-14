using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Datasets.Dtos;
using Mediator;

namespace DataCast.Application.Features.Datasets.Commands.StageDatasetFile;

// Step 1 of the upload wizard: store the file, detect its format and return a preview.
public sealed record StageDatasetFileCommand(string FileName, long FileSize, Stream Content)
    : ICommand<Result<DatasetPreviewDto>>;

public sealed class StageDatasetFileCommandHandler(IFileStorage storage, ITabularFileReader reader)
    : ICommandHandler<StageDatasetFileCommand, Result<DatasetPreviewDto>>
{
    public async ValueTask<Result<DatasetPreviewDto>> Handle(
        StageDatasetFileCommand command,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(command.FileName).ToLowerInvariant();
        var key = await storage.SaveAsync(command.Content, DatasetFileRules.StagingFolder, extension, cancellationToken);

        var inspection = await reader.InspectAsync(key, cancellationToken);
        if (inspection.IsFailure)
        {
            await storage.DeleteAsync(key, cancellationToken);
            return Result<DatasetPreviewDto>.Failure(inspection.Errors);
        }

        var preview = await reader.ReadAsync(key, inspection.Value.Format, DatasetFileRules.PreviewRowCount, cancellationToken);
        if (preview.IsFailure)
        {
            await storage.DeleteAsync(key, cancellationToken);
            return Result<DatasetPreviewDto>.Failure(preview.Errors);
        }

        return new DatasetPreviewDto(key, command.FileName, inspection.Value.Format, inspection.Value.SheetNames, preview.Value);
    }
}
