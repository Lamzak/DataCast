using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Common.Serialization;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Datasets.Commands.CreateDataset;

// Step 2 of the upload wizard: read the whole staged file, profile it and save the dataset.
public sealed record CreateDatasetCommand(string FileKey, string OriginalFileName, string Name, FileFormat Format)
    : ICommand<Result<Guid>>;

public sealed class CreateDatasetCommandHandler(
    IFileStorage storage,
    ITabularFileReader reader,
    IDatasetProfiler profiler,
    IBaseRepository<Dataset> repository)
    : ICommandHandler<CreateDatasetCommand, Result<Guid>>
{
    public async ValueTask<Result<Guid>> Handle(CreateDatasetCommand command, CancellationToken cancellationToken)
    {
        if (!storage.Exists(command.FileKey))
            return DatasetErrors.StagedFileMissing;

        var data = await reader.ReadAsync(command.FileKey, command.Format, cancellationToken: cancellationToken);
        if (data.IsFailure)
            return Result<Guid>.Failure(data.Errors);
        if (data.Value.RowCount == 0)
            return DatasetErrors.NoDataRows;

        // CPU-bound; keep it off the Blazor circuit's synchronization context.
        var profile = await Task.Run(() => profiler.Profile(data.Value, command.Format), cancellationToken);

        var dataset = new Dataset
        {
            Name = command.Name.Trim(),
            OriginalFileName = command.OriginalFileName,
            StoragePath = command.FileKey,
            FileSizeBytes = storage.GetSize(command.FileKey),
            RowCount = profile.RowCount,
            ColumnCount = profile.ColumnCount,
            Format = JsonDefaults.Serialize(command.Format),
            Profile = JsonDefaults.Serialize(profile),
            QualityScore = profile.QualityScore
        };

        dataset.Columns = profile.Columns
            .Select(c => new DatasetColumn
            {
                DatasetId = dataset.Id,
                Name = c.Name,
                Ordinal = c.Ordinal,
                DataType = c.DataType,
                MissingCount = c.MissingCount,
                DistinctCount = c.DistinctCount
            })
            .ToList();

        var extension = Path.GetExtension(command.FileKey);
        dataset.StoragePath = await storage.MoveAsync(
            command.FileKey, DatasetFileRules.DatasetsFolder, $"{dataset.Id:N}{extension}", cancellationToken);

        try
        {
            await repository.AddAsync(dataset, cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(dataset.StoragePath, CancellationToken.None);
            throw;
        }

        return dataset.Id;
    }
}
