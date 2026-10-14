using DataCast.Application.Common.Interfaces;
using Hangfire;

namespace DataCast.Infrastructure.BackgroundJobs;

internal sealed class HangfireJobScheduler(IBackgroundJobClient client) : IBackgroundJobScheduler
{
    public string EnqueueAnalysis(Guid analysisId) =>
        client.Enqueue<AnalysisJob>(job => job.RunAsync(analysisId, CancellationToken.None));
}
