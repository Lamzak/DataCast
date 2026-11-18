using DataCast.Application.Features.Datasets;
using DataCast.Infrastructure.Storage;
using Microsoft.Extensions.Logging;

namespace DataCast.Infrastructure.BackgroundJobs;

// Uploads wait in staging until the user confirms the format; abandoned ones are removed after a day.
// Runs for all companies, so it uses the plain storage instead of the company-scoped one.
internal sealed class StagingCleanupJob(LocalFileStorage storage, TimeProvider time, ILogger<StagingCleanupJob> logger)
{
    public const string Id = "staging-cleanup";

    internal static readonly TimeSpan MaxAge = TimeSpan.FromHours(24);

    public async Task<int> RunAsync()
    {
        var cutoff = time.GetUtcNow().UtcDateTime - MaxAge;

        // The top-level staging folder holds uploads from before companies existed.
        var expired = storage.ListFolders(CompanyFileStorage.CompaniesFolder)
            .Select(company => $"{company}/{DatasetFileRules.StagingFolder}")
            .Prepend(DatasetFileRules.StagingFolder)
            .SelectMany(folder => storage.ListOlderThan(folder, cutoff))
            .ToList();
        foreach (var key in expired)
            await storage.DeleteAsync(key);

        if (expired.Count > 0)
            logger.LogInformation("Deleted {Count} staging file(s) older than {Hours} hours", expired.Count, MaxAge.TotalHours);
        return expired.Count;
    }
}
