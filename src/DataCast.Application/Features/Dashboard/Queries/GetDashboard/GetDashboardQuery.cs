using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Analyses.Dtos;
using DataCast.Application.Features.Datasets.Dtos;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Dashboard.Queries.GetDashboard;

// Counts per section: descriptions (Analizo), models and forecasts (Parashiko), and the files scored with a model.
public sealed record DashboardDto(
    int DatasetCount,
    int DescriptionCount,
    int ModelCount,
    int ScoredFileCount,
    IReadOnlyList<AnalysisListItemDto> RecentAnalyses,
    IReadOnlyList<DatasetListItemDto> RecentDatasets);

public sealed record GetDashboardQuery : IQuery<Result<DashboardDto>>;

public sealed class GetDashboardQueryHandler(
    IBaseRepository<Dataset> datasets,
    IBaseRepository<Analysis> analyses,
    IBaseRepository<Prediction> predictions)
    : IQueryHandler<GetDashboardQuery, Result<DashboardDto>>
{
    private const int RecentCount = 5;

    public async ValueTask<Result<DashboardDto>> Handle(GetDashboardQuery query, CancellationToken cancellationToken)
    {
        var recentAnalyses = await analyses.ListAsync(
            a => new AnalysisListItemDto(a.Id, a.DatasetId, a.Dataset.Name, a.Question, a.TaskType, a.TargetColumn, a.Status, a.CreatedAt),
            orderBy: q => q.OrderByDescending(a => a.CreatedAt),
            cancellationToken: cancellationToken,
            take: RecentCount);

        var recentDatasets = await datasets.ListAsync(
            d => new DatasetListItemDto(d.Id, d.Name, d.OriginalFileName, d.RowCount, d.ColumnCount, d.QualityScore, d.CreatedAt),
            orderBy: q => q.OrderByDescending(d => d.CreatedAt),
            cancellationToken: cancellationToken,
            take: RecentCount);

        return new DashboardDto(
            await datasets.CountAsync(cancellationToken: cancellationToken),
            await analyses.CountAsync(AnalysisSections.In(AnalysisSection.Describe), cancellationToken),
            await analyses.CountAsync(AnalysisSections.In(AnalysisSection.Predict), cancellationToken),
            await predictions.CountAsync(cancellationToken: cancellationToken),
            recentAnalyses,
            recentDatasets);
    }
}
