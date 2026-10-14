using DataCast.Application.Common.Interfaces;
using DataCast.Application.Features.Datasets;
using Microsoft.Extensions.Logging;

namespace DataCast.Infrastructure.BackgroundJobs;

// Uploads wait in staging until the user confirms the format; abandoned ones are removed after a day.
internal sealed class StagingCleanupJob(IFileStorage storage, TimeProvider time, ILogger<StagingCleanupJob> logger)
{
    public const string Id = "staging-cleanup";

    internal static readonly TimeSpan MaxAge = TimeSpan.FromHours(24);

    public async Task<int> RunAsync()
    {
        var expired = storage.ListOlderThan(DatasetFileRules.StagingFolder, time.GetUtcNow().UtcDateTime - MaxAge);
        foreach (var key in expired)
            await storage.DeleteAsync(key);

        if (expired.Count > 0)
            logger.LogInformation("Deleted {Count} staging file(s) older than {Hours} hours", expired.Count, MaxAge.TotalHours);
        return expired.Count;
    }
}
