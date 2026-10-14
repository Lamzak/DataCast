using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Common.Serialization;
using DataCast.Application.Features.Analyses.Validation;
using DataCast.Application.Features.Datasets;
using DataCast.Domain.Entities;
using DataCast.Domain.Enums;
using FluentValidation;
using Mediator;

namespace DataCast.Application.Features.Analyses.Commands.CreateAnalysis;

// Saves a confirmed plan and queues training in the background.
public sealed record CreateAnalysisCommand(Guid DatasetId, string Question, AnalysisPlan Plan) : ICommand<Result<Guid>>;

public sealed class CreateAnalysisCommandHandler(
    IBaseRepository<Dataset> datasets,
    IBaseRepository<Analysis> analyses,
    IValidator<PlanValidationInput> planValidator,
    IBackgroundJobScheduler scheduler)
    : ICommandHandler<CreateAnalysisCommand, Result<Guid>>
{
    public async ValueTask<Result<Guid>> Handle(CreateAnalysisCommand command, CancellationToken cancellationToken)
    {
        var dataset = await datasets.FirstOrDefaultAsync(
            d => d.Id == command.DatasetId, d => new { d.UserId, d.Profile }, cancellationToken);
        if (dataset is null)
            return DatasetErrors.NotFound;

        var profile = JsonDefaults.Deserialize<DatasetProfile>(dataset.Profile);
        if (profile is null)
            return DatasetErrors.ProfileMissing;

        var validation = await planValidator.ValidateAsync(new PlanValidationInput(command.Plan, profile), cancellationToken);
        if (!validation.IsValid)
            return Result<Guid>.Failure(validation.Errors.Select(e => Error.Validation(e.ErrorCode, e.ErrorMessage)).ToList());

        var analysis = new Analysis
        {
            UserId = dataset.UserId,
            DatasetId = command.DatasetId,
            Question = command.Question.Trim(),
            TaskType = command.Plan.TaskType,
            TargetColumn = command.Plan.TargetColumn,
            Plan = JsonDefaults.Serialize(command.Plan),
            Status = AnalysisStatus.Queued
        };

        await analyses.AddAsync(analysis, cancellationToken);
        scheduler.EnqueueAnalysis(analysis.Id);

        return analysis.Id;
    }
}
