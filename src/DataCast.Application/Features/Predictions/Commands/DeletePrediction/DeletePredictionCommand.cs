using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Predictions.Commands.DeletePrediction;

// Removes the prediction and its scored file; the analysis and its model stay.
public sealed record DeletePredictionCommand(Guid Id) : ICommand<Result>;

public sealed class DeletePredictionCommandHandler(IBaseRepository<Prediction> repository, IFileStorage storage)
    : ICommandHandler<DeletePredictionCommand, Result>
{
    public async ValueTask<Result> Handle(DeletePredictionCommand command, CancellationToken cancellationToken)
    {
        var resultPath = await repository.FirstOrDefaultAsync(p => p.Id == command.Id, p => p.ResultPath, cancellationToken);
        if (resultPath is null)
            return PredictionErrors.NotFound;

        await repository.DeleteAsync(command.Id, cancellationToken);
        await storage.DeleteAsync(resultPath, cancellationToken);
        return Result.Success();
    }
}
