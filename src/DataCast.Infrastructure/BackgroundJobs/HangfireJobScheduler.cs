using DataCast.Application.Common.Interfaces;
using Hangfire;

namespace DataCast.Infrastructure.BackgroundJobs;

// A job has no signed-in user, so it carries the company it works for.
internal sealed class HangfireJobScheduler(IBackgroundJobClient client, ICurrentUser user) : IBackgroundJobScheduler
{
    public string EnqueueAnalysis(Guid analysisId)
    {
        var companyId = user.CompanyId ?? throw new InvalidOperationException("An analysis can only be queued for a company.");
        return client.Enqueue<AnalysisJob>(job => job.RunAsync(analysisId, companyId, CancellationToken.None));
    }
}
