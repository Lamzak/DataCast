using DataCast.Application.Common.Interfaces;
using DataCast.Infrastructure.Storage;
using Microsoft.Extensions.Options;

namespace DataCast.UnitTests.Companies;

public sealed class CompanyFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "datacast-tests", Guid.NewGuid().ToString("N"));
    private readonly LocalFileStorage _disk;
    private readonly Guid _companyA = Guid.CreateVersion7();
    private readonly Guid _companyB = Guid.CreateVersion7();

    public CompanyFileStorageTests()
    {
        _disk = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = _root }), new TestHostEnvironment(_root));
    }

    [Fact]
    public async Task New_files_go_under_the_company_folder()
    {
        var key = await SaveAsync(_companyA, "datasets");

        Assert.StartsWith($"companies/{_companyA:N}/datasets/", key);
        Assert.True(For(_companyA).Exists(key));
    }

    [Fact]
    public async Task Another_companys_files_are_refused()
    {
        var key = await SaveAsync(_companyB, "models");
        var storage = For(_companyA);

        Assert.Throws<InvalidOperationException>(() => storage.Exists(key));
        Assert.Throws<InvalidOperationException>(() => storage.OpenRead(key));
        await Assert.ThrowsAsync<InvalidOperationException>(() => storage.DeleteAsync(key, TestContext.Current.CancellationToken));
        Assert.True(_disk.Exists(key));
    }

    [Fact]
    public void Keys_that_climb_out_of_a_folder_are_refused()
    {
        var key = $"datasets/../companies/{_companyB:N}/models/x.zip";

        Assert.Throws<InvalidOperationException>(() => For(_companyA).Exists(key));
    }

    [Fact]
    public void Files_need_a_company()
    {
        var storage = For(companyId: null);

        Assert.Throws<InvalidOperationException>(() => storage.ListOlderThan("staging", DateTime.UtcNow));
    }

    private async Task<string> SaveAsync(Guid companyId, string folder)
    {
        using var content = new MemoryStream("a,b\n1,2\n"u8.ToArray());
        return await For(companyId).SaveAsync(content, folder, ".csv", TestContext.Current.CancellationToken);
    }

    private CompanyFileStorage For(Guid? companyId) => new(_disk, new FixedCompany(companyId));

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private sealed class FixedCompany(Guid? companyId) : ICurrentUser
    {
        public string? UserId => null;
        public Guid? CompanyId => companyId;
        public string? CompanyName => null;
        public bool IsOwner => false;
    }
}
