using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Datasets.Commands.DeleteDataset;

public sealed record DeleteDatasetCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteDatasetCommandHandler(IBaseRepository<Dataset> repository, IFileStorage storage, AnalysisFiles files)
    : ICommandHandler<DeleteDatasetCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteDatasetCommand command, CancellationToken cancellationToken)
    {
        var storagePath = await repository.FirstOrDefaultAsync(
            d => d.Id == command.Id, d => d.StoragePath, cancellationToken);

        if (storagePath is null)
            return DatasetErrors.NotFound;

        var analysisFiles = await files.CollectAsync(a => a.DatasetId == command.Id, cancellationToken);
        if (analysisFiles.IsFailure)
            return Result.Failure(analysisFiles.Errors);

        // Columns, analyses and predictions are removed by the database cascade; their files are not.
        await repository.DeleteAsync(command.Id, cancellationToken);
        await storage.DeleteAsync(storagePath, cancellationToken);
        await files.DeleteAsync(analysisFiles.Value, cancellationToken);

        return Result.Success();
    }
}
