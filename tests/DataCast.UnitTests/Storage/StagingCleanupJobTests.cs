using DataCast.Infrastructure.BackgroundJobs;
using DataCast.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.UnitTests.Storage;

public sealed class StagingCleanupJobTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "datacast-tests", Guid.NewGuid().ToString("N"));
    private readonly LocalFileStorage _storage;

    public StagingCleanupJobTests()
    {
        _storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = _root }), new TestHostEnvironment(_root));
    }

    [Fact]
    public async Task Deletes_only_staging_files_older_than_a_day()
    {
        var expired = await SaveAsync("staging", DateTime.UtcNow.AddHours(-25));
        var recent = await SaveAsync("staging", DateTime.UtcNow.AddHours(-2));
        var dataset = await SaveAsync("datasets", DateTime.UtcNow.AddDays(-30));

        var job = new StagingCleanupJob(_storage, TimeProvider.System, NullLogger<StagingCleanupJob>.Instance);
        var deleted = await job.RunAsync();

        Assert.Equal(1, deleted);
        Assert.False(_storage.Exists(expired));
        Assert.True(_storage.Exists(recent));
        Assert.True(_storage.Exists(dataset));
    }

    [Fact]
    public async Task Cleans_the_staging_folder_of_every_company()
    {
        var companyA = await SaveAsync($"companies/{Guid.NewGuid():N}/staging", DateTime.UtcNow.AddHours(-30));
        var companyB = await SaveAsync($"companies/{Guid.NewGuid():N}/staging", DateTime.UtcNow.AddHours(-30));
        var model = await SaveAsync($"companies/{Guid.NewGuid():N}/models", DateTime.UtcNow.AddDays(-30));

        var job = new StagingCleanupJob(_storage, TimeProvider.System, NullLogger<StagingCleanupJob>.Instance);

        Assert.Equal(2, await job.RunAsync());
        Assert.False(_storage.Exists(companyA));
        Assert.False(_storage.Exists(companyB));
        Assert.True(_storage.Exists(model));
    }

    [Fact]
    public async Task Does_nothing_when_there_is_no_staging_folder()
    {
        var job = new StagingCleanupJob(_storage, TimeProvider.System, NullLogger<StagingCleanupJob>.Instance);

        Assert.Equal(0, await job.RunAsync());
    }

    private async Task<string> SaveAsync(string folder, DateTime lastWriteUtc)
    {
        using var content = new MemoryStream("a,b\n1,2\n"u8.ToArray());
        var key = await _storage.SaveAsync(content, folder, ".csv");
        File.SetLastWriteTimeUtc(Path.Combine(_root, key), lastWriteUtc);
        return key;
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}
