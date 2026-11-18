using DataCast.Application.Common.Paging;
using DataCast.Application.Features.Datasets.Queries.GetDatasetsPage;
using DataCast.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataCast.UnitTests.Companies;

// One company never reads, changes or deletes another company's rows, whatever the handler asks for.
public sealed class CompanyIsolationTests(CompanyDatabase database) : IClassFixture<CompanyDatabase>
{
    private CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_company_only_sees_its_own_rows()
    {
        Assert.SkipUnless(database.Available, "Postgres on port 5433 is not running (docker compose up -d).");
        var own = await AddDatasetAsync(database.CompanyA, "own");
        var other = await AddDatasetAsync(database.CompanyB, "other");
        var repository = database.Repository<Dataset>(database.CompanyA);

        var names = await repository.ListAsync(d => d.Name, cancellationToken: Token);
        var page = await repository.PageAsync(new PageRequest(), DatasetColumns.List, d => d.Id, cancellationToken: Token);

        Assert.Contains("own", names);
        Assert.DoesNotContain("other", names);
        Assert.NotNull(await repository.GetByIdAsync(own.Id, Token));
        Assert.Null(await repository.GetByIdAsync(other.Id, Token));
        Assert.False(await repository.AnyAsync(d => d.Id == other.Id, Token));
        Assert.DoesNotContain(other.Id, page.Items);
    }

    [Fact]
    public async Task New_rows_get_the_current_company_and_user()
    {
        Assert.SkipUnless(database.Available, "Postgres on port 5433 is not running (docker compose up -d).");

        var dataset = await database.Repository<Dataset>(database.CompanyA, "user-a").AddAsync(NewDataset("stamped"), Token);

        await using var context = database.NewContext();
        var saved = await context.Datasets.IgnoreQueryFilters().Include(d => d.Columns).SingleAsync(d => d.Id == dataset.Id, Token);
        Assert.Equal(database.CompanyA, saved.CompanyId);
        Assert.Equal("user-a", saved.UserId);
        Assert.All(saved.Columns, c => Assert.Equal(database.CompanyA, c.CompanyId));
    }

    [Fact]
    public async Task Deleting_another_companys_row_deletes_nothing()
    {
        Assert.SkipUnless(database.Available, "Postgres on port 5433 is not running (docker compose up -d).");
        var other = await AddDatasetAsync(database.CompanyB, "kept");

        var deleted = await database.Repository<Dataset>(database.CompanyA).DeleteAsync(other.Id, Token);

        Assert.False(deleted);
        Assert.NotNull(await database.Repository<Dataset>(database.CompanyB).GetByIdAsync(other.Id, Token));
    }

    [Fact]
    public async Task Saving_another_companys_row_fails()
    {
        Assert.SkipUnless(database.Available, "Postgres on port 5433 is not running (docker compose up -d).");
        var other = await AddDatasetAsync(database.CompanyB, "untouched");
        other.Name = "changed";

        await Assert.ThrowsAsync<InvalidOperationException>(() => database.Repository<Dataset>(database.CompanyA).UpdateAsync(other, Token));
        Assert.Equal("untouched", (await database.Repository<Dataset>(database.CompanyB).GetByIdAsync(other.Id, Token))!.Name);
    }

    [Fact]
    public async Task Without_a_company_nothing_is_read_or_saved()
    {
        Assert.SkipUnless(database.Available, "Postgres on port 5433 is not running (docker compose up -d).");
        await AddDatasetAsync(database.CompanyA, "hidden");
        var anonymous = database.Repository<Dataset>(companyId: null);

        Assert.Equal(0, await anonymous.CountAsync(cancellationToken: Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => anonymous.AddAsync(NewDataset("orphan"), Token));
    }

    private Task<Dataset> AddDatasetAsync(Guid companyId, string name) =>
        database.Repository<Dataset>(companyId).AddAsync(NewDataset(name), Token);

    private static Dataset NewDataset(string name)
    {
        var dataset = new Dataset { Name = name, OriginalFileName = $"{name}.csv", StoragePath = $"datasets/{name}.csv" };
        dataset.Columns = [new DatasetColumn { DatasetId = dataset.Id, Name = "value", Ordinal = 0 }];
        return dataset;
    }
}
