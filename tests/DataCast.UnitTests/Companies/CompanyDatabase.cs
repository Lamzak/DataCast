using DataCast.Application.Common.Interfaces;
using DataCast.Domain.Entities;
using DataCast.Infrastructure.Persistence;
using DataCast.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DataCast.UnitTests.Companies;

// A throwaway database on the local Postgres (docker compose), migrated like the app's and dropped afterwards.
// Tests skip when the server is not running. Override the server with DATACAST_TEST_DATABASE.
public sealed class CompanyDatabase : IAsyncLifetime
{
    private const string DefaultServer = "Host=localhost;Port=5433;Username=datacast;Password=datacast;Timeout=3";

    private readonly string _server = Environment.GetEnvironmentVariable("DATACAST_TEST_DATABASE") ?? DefaultServer;
    private readonly string _name = $"datacast_tests_{Guid.NewGuid():N}";

    public bool Available { get; private set; }

    public Guid CompanyA { get; } = Guid.CreateVersion7();
    public Guid CompanyB { get; } = Guid.CreateVersion7();

    public DbContextOptions<AppDbContext> Options => new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(ConnectionString)
        .UseSnakeCaseNamingConvention()
        .Options;

    public string ConnectionString => new NpgsqlConnectionStringBuilder(_server) { Database = _name }.ConnectionString;

    public ValueTask InitializeAsync() => InitializeAsync(targetMigration: null);

    // With a target migration the database stops there and gets no companies (for testing a later migration).
    public async ValueTask InitializeAsync(string? targetMigration)
    {
        try
        {
            await ExecuteOnServerAsync($"CREATE DATABASE {_name}");
        }
        catch (NpgsqlException)
        {
            return;
        }

        Available = true;
        await using var context = NewContext();
        if (targetMigration is not null)
        {
            await context.GetService<IMigrator>().MigrateAsync(targetMigration);
            return;
        }

        await context.Database.MigrateAsync();
        context.Companies.AddRange(new Company { Id = CompanyA, Name = "A" }, new Company { Id = CompanyB, Name = "B" });
        await context.SaveChangesAsync();
    }

    // A context without a company, like the one Identity and migrations use.
    public AppDbContext NewContext() => new(Options);

    public IBaseRepository<T> Repository<T>(Guid? companyId, string? userId = null) where T : Domain.Common.BaseEntity =>
        new BaseRepository<T>(new CompanyContextFactory(new Factory(Options), new FixedUser(companyId, userId)));

    public async ValueTask DisposeAsync()
    {
        if (!Available)
            return;

        NpgsqlConnection.ClearAllPools();
        await ExecuteOnServerAsync($"DROP DATABASE IF EXISTS {_name} WITH (FORCE)");
    }

    private async Task ExecuteOnServerAsync(string sql)
    {
        var builder = new NpgsqlConnectionStringBuilder(_server) { Database = "postgres" };
        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class Factory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }

    private sealed class FixedUser(Guid? companyId, string? userId) : ICurrentUser
    {
        public string? UserId => userId;
        public Guid? CompanyId => companyId;
        public string? CompanyName => null;
        public bool IsOwner => false;
    }
}
