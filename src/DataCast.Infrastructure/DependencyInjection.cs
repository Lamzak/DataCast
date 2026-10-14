using System.Text;
using DataCast.Application.Common.Interfaces;
using DataCast.Infrastructure.BackgroundJobs;
using DataCast.Infrastructure.Files;
using DataCast.Infrastructure.Persistence;
using DataCast.Infrastructure.Persistence.Repositories;
using DataCast.Infrastructure.Storage;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DataCast.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("Connection string 'Database' is not configured.");

        services.AddDbContextFactory<AppDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        services.AddSingleton(typeof(IBaseRepository<>), typeof(BaseRepository<>));
        services.AddSingleton<IAnalysisProgressNotifier, AnalysisProgressNotifier>();

        // Windows-1252 and other legacy code pages used by older Excel/CSV exports.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<ITabularFileReader, TabularFileReader>();

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));

        // Training is CPU-heavy; two parallel jobs keep the web app responsive.
        services.AddHangfireServer(options => options.WorkerCount = 2);
        services.AddTransient<AnalysisJob>();
        services.AddTransient<StagingCleanupJob>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IBackgroundJobScheduler, HangfireJobScheduler>();

        return services;
    }

    public static void ScheduleRecurringJobs(this IServiceProvider services) =>
        services.GetRequiredService<IRecurringJobManager>()
            .AddOrUpdate<StagingCleanupJob>(StagingCleanupJob.Id, job => job.RunAsync(), Cron.Hourly());

    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        var contextFactory = services.GetRequiredService<IDbContextFactory<AppDbContext>>();
        await using var context = await contextFactory.CreateDbContextAsync();
        await context.Database.MigrateAsync();
    }
}
