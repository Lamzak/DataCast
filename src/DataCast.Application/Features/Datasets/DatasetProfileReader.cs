using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Common.Serialization;
using DataCast.Domain.Entities;

namespace DataCast.Application.Features.Datasets;

public sealed record StoredProfile(Guid Id, string Name, string? UserId, DatasetProfile Profile, string? Title = null)
{
    // The name the AI sees: with the file's title, the topic and unit are clear even when column names are not.
    public string Description => Title is null ? Name : $"{Name} (file title: \"{Title}\")";
}

// Loads a dataset's stored profile; shared by the planning, agent and analysis handlers.
public sealed class DatasetProfileReader(IBaseRepository<Dataset> datasets)
{
    public async Task<Result<StoredProfile>> GetAsync(Guid datasetId, CancellationToken cancellationToken)
    {
        var row = await datasets.FirstOrDefaultAsync(
            d => d.Id == datasetId, d => new { d.Id, d.Name, d.UserId, d.Profile, d.Format }, cancellationToken);
        if (row is null)
            return DatasetErrors.NotFound;

        var profile = JsonDefaults.Deserialize<DatasetProfile>(row.Profile);
        return profile is null
            ? DatasetErrors.ProfileMissing
            : new StoredProfile(row.Id, row.Name, row.UserId, profile, JsonDefaults.Deserialize<FileFormat>(row.Format)?.Title);
    }
}
