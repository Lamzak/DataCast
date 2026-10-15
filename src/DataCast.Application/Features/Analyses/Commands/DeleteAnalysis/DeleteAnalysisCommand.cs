using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Analyses.Commands.DeleteAnalysis;

// Removes the analysis, its predictions (database cascade) and their files: the model and the scored files.
public sealed record DeleteAnalysisCommand(Guid Id) : ICommand<Result>;

public sealed class DeleteAnalysisCommandHandler(IBaseRepository<Analysis> repository, AnalysisFiles files)
    : ICommandHandler<DeleteAnalysisCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteAnalysisCommand command, CancellationToken cancellationToken)
    {
        if (!await repository.AnyAsync(a => a.Id == command.Id, cancellationToken))
            return AnalysisErrors.NotFound;

        var keys = await files.CollectAsync(a => a.Id == command.Id, cancellationToken);
        if (keys.IsFailure)
            return Result.Failure(keys.Errors);

        await repository.DeleteAsync(command.Id, cancellationToken);
        await files.DeleteAsync(keys.Value, cancellationToken);
        return Result.Success();
    }
}
