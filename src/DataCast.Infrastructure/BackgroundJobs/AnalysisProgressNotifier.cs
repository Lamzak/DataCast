using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using Microsoft.Extensions.Logging;

namespace DataCast.Infrastructure.BackgroundJobs;

// Works because the Hangfire server runs in the same process as the Blazor app.
internal sealed class AnalysisProgressNotifier(ILogger<AnalysisProgressNotifier> logger) : IAnalysisProgressNotifier
{
    public event Func<AnalysisProgress, Task>? ProgressChanged;

    public async Task NotifyAsync(AnalysisProgress progress)
    {
        if (ProgressChanged is null)
            return;

        // One failing subscriber (e.g. a closed circuit) must not block the others.
        foreach (var handler in ProgressChanged.GetInvocationList().Cast<Func<AnalysisProgress, Task>>())
        {
            try
            {
                await handler(progress);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Progress subscriber failed for analysis {AnalysisId}", progress.AnalysisId);
            }
        }
    }
}
