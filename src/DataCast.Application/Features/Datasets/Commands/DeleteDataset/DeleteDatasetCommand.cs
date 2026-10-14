using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Datasets.Commands.DeleteDataset;

public sealed record DeleteDatasetCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteDatasetCommandHandler(IBaseRepository<Dataset> repository, IFileStorage storage)
    : ICommandHandler<DeleteDatasetCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteDatasetCommand command, CancellationToken cancellationToken)
    {
        var storagePath = await repository.FirstOrDefaultAsync(
            d => d.Id == command.Id, d => d.StoragePath, cancellationToken);

        if (storagePath is null)
            return DatasetErrors.NotFound;

        // Columns and analyses are removed by the database cascade.
        await repository.DeleteAsync(command.Id, cancellationToken);
        await storage.DeleteAsync(storagePath, cancellationToken);

        return Result.Success();
    }
}
