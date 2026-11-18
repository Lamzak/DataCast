using Microsoft.EntityFrameworkCore;

namespace DataCast.UnitTests.Companies;

// Data uploaded before accounts existed must survive the migration and belong to one default company.
public sealed class AddCompaniesMigrationTests
{
    private static readonly Guid DefaultCompanyId = new("00000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Existing_rows_move_to_the_default_company()
    {
        var database = new CompanyDatabase();
        await database.InitializeAsync("20261014221032_AddPredictions");
        try
        {
            Assert.SkipUnless(database.Available, "Postgres on port 5433 is not running (docker compose up -d).");
            var datasetId = Guid.CreateVersion7();
            await using var context = database.NewContext();
            await context.Database.ExecuteSqlAsync(
                $"INSERT INTO datasets (id, name, original_file_name, storage_path, file_size_bytes, row_count, column_count, created_at) VALUES ({datasetId}, 'old', 'old.csv', 'datasets/old.csv', 1, 1, 1, now())",
                TestContext.Current.CancellationToken);

            await context.Database.MigrateAsync(TestContext.Current.CancellationToken);

            var dataset = await context.Datasets.IgnoreQueryFilters().SingleAsync(d => d.Id == datasetId, TestContext.Current.CancellationToken);
            Assert.Equal(DefaultCompanyId, dataset.CompanyId);
            Assert.True(await context.Companies.AnyAsync(c => c.Id == DefaultCompanyId, TestContext.Current.CancellationToken));
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [Fact]
    public async Task An_empty_database_gets_no_default_company()
    {
        var database = new CompanyDatabase();
        await database.InitializeAsync("20261014221032_AddPredictions");
        try
        {
            Assert.SkipUnless(database.Available, "Postgres on port 5433 is not running (docker compose up -d).");
            await using var context = database.NewContext();

            await context.Database.MigrateAsync(TestContext.Current.CancellationToken);

            Assert.False(await context.Companies.AnyAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            await database.DisposeAsync();
        }
    }
}
