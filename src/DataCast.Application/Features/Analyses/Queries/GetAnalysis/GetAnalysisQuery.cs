using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Common.Serialization;
using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Analyses.Queries.GetAnalysis;

public sealed record GetAnalysisQuery(Guid Id) : IQuery<Result<AnalysisDto>>;

public sealed class GetAnalysisQueryHandler(IBaseRepository<Analysis> repository)
    : IQueryHandler<GetAnalysisQuery, Result<AnalysisDto>>
{
    public async ValueTask<Result<AnalysisDto>> Handle(GetAnalysisQuery query, CancellationToken cancellationToken)
    {
        var row = await repository.FirstOrDefaultAsync(
            a => a.Id == query.Id,
            a => new
            {
                a.Id, a.DatasetId, DatasetName = a.Dataset.Name, a.Question, a.TaskType, a.TargetColumn, a.Status,
                a.Plan, a.Metrics, a.Report, a.ErrorMessage, a.CreatedAt, a.StartedAt, a.CompletedAt
            },
            cancellationToken);

        if (row is null)
            return AnalysisErrors.NotFound;

        return new AnalysisDto(
            row.Id, row.DatasetId, row.DatasetName, row.Question, row.TaskType, row.TargetColumn, row.Status,
            JsonDefaults.Deserialize<AnalysisPlan>(row.Plan),
            JsonDefaults.Deserialize<TrainingResult>(row.Metrics),
            JsonDefaults.Deserialize<AnalysisReport>(row.Report),
            row.ErrorMessage, row.CreatedAt, row.StartedAt, row.CompletedAt);
    }
}
