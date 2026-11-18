using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Serialization;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Entities;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.Identity;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DataCast.Infrastructure.BackgroundJobs;

// Runs one analysis: Queued -> Profiling (prepare data) -> Training (AutoML or SSA) -> Explaining (LLM summary)
// -> Completed / Failed.
// Every status change is saved and pushed to open pages through the notifier.
public sealed class AnalysisJob(
    IBaseRepository<Analysis> analyses,
    IBaseRepository<Dataset> datasets,
    ITabularFileReader reader,
    IMlEngine engine,
    IForecastEngine forecastEngine,
    IDescriptionEngine descriptionEngine,
    IAnalysisAgent agent,
    IFileStorage storage,
    IAnalysisProgressNotifier notifier,
    CurrentUser currentUser,
    ILogger<AnalysisJob> logger)
{
    private const string ModelsFolder = "models";

    // A failed run is shown to the user instead of being retried silently.
    [AutomaticRetry(Attempts = 0)]
    public async Task RunAsync(Guid analysisId, Guid companyId, CancellationToken cancellationToken)
    {
        // Reads and writes below are limited to this company, like on its pages.
        currentUser.UseCompany(companyId);

        var analysis = await analyses.GetByIdAsync(analysisId, cancellationToken);
        if (analysis is null)
        {
            logger.LogWarning("Analysis {AnalysisId} no longer exists", analysisId);
            return;
        }

        try
        {
            analysis.StartedAt = DateTime.UtcNow;
            await SetStatusAsync(analysis, AnalysisStatus.Profiling, cancellationToken);

            var dataset = await datasets.FirstOrDefaultAsync(
                d => d.Id == analysis.DatasetId, d => new { d.StoragePath, d.Format, d.Profile }, cancellationToken);
            var plan = JsonDefaults.Deserialize<AnalysisPlan>(analysis.Plan);
            var format = JsonDefaults.Deserialize<FileFormat>(dataset?.Format);
            var profile = JsonDefaults.Deserialize<DatasetProfile>(dataset?.Profile);
            if (dataset is null || plan is null || format is null || profile is null)
            {
                await FailAsync(analysis, AnalysisErrors.TrainingFailed.Code, cancellationToken);
                return;
            }

            var data = await reader.ReadAsync(dataset.StoragePath, format, cancellationToken: cancellationToken);
            if (data.IsFailure)
            {
                await FailAsync(analysis, data.FirstError!.Code, cancellationToken);
                return;
            }

            await SetStatusAsync(analysis, AnalysisStatus.Training, cancellationToken);

            // Both engines are synchronous and CPU-bound; AutoML progress goes straight to the notifier.
            var trained = await Task.Run(() => plan.TaskType switch
            {
                MlTaskType.Forecasting => forecastEngine.Forecast(data.Value, format, profile, plan, cancellationToken),
                MlTaskType.Description => descriptionEngine.Describe(data.Value, format, profile, plan),
                _ => engine.Train(
                    data.Value, format, profile, plan,
                    modelsTried => _ = notifier.NotifyAsync(new AnalysisProgress(analysisId, AnalysisStatus.Training, modelsTried)),
                    cancellationToken)
            }, cancellationToken);

            if (trained.IsFailure)
            {
                await FailAsync(analysis, trained.FirstError!.Code, cancellationToken);
                return;
            }

            if (trained.Value.ModelZip.Length > 0)
            {
                using var model = new MemoryStream(trained.Value.ModelZip);
                analysis.ModelPath = await storage.SaveAsync(model, ModelsFolder, ".zip", cancellationToken);
            }
            analysis.Metrics = JsonDefaults.Serialize(trained.Value.Result);
            await SetStatusAsync(analysis, AnalysisStatus.Explaining, cancellationToken);

            // The summary is optional: without it the analysis still completes with all its numbers.
            var report = await agent.ExplainAsync(analysis.Question, plan, trained.Value.Result, cancellationToken);
            if (report.IsSuccess)
                analysis.Report = JsonDefaults.Serialize(report.Value);
            else
                logger.LogWarning("No AI summary for analysis {AnalysisId}: {Code}", analysisId, report.FirstError!.Code);

            analysis.CompletedAt = DateTime.UtcNow;
            await SetStatusAsync(analysis, AnalysisStatus.Completed, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Analysis {AnalysisId} failed", analysisId);
            await FailAsync(analysis, AnalysisErrors.TrainingFailed.Code, CancellationToken.None);
        }
    }

    private async Task SetStatusAsync(Analysis analysis, AnalysisStatus status, CancellationToken cancellationToken)
    {
        analysis.Status = status;
        await analyses.UpdateAsync(analysis, cancellationToken);
        await notifier.NotifyAsync(new AnalysisProgress(analysis.Id, status));
    }

    // Stores the error code; the UI shows it in the selected language.
    private async Task FailAsync(Analysis analysis, string errorCode, CancellationToken cancellationToken)
    {
        analysis.ErrorMessage = errorCode;
        analysis.CompletedAt = DateTime.UtcNow;
        await SetStatusAsync(analysis, AnalysisStatus.Failed, cancellationToken);
    }
}
