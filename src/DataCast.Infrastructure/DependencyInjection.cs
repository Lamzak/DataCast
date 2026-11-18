using System.Text;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Features.Accounts;
using DataCast.Infrastructure.BackgroundJobs;
using DataCast.Infrastructure.Email;
using DataCast.Infrastructure.Files;
using DataCast.Infrastructure.Identity;
using DataCast.Infrastructure.Persistence;
using DataCast.Infrastructure.Persistence.Repositories;
using DataCast.Infrastructure.Storage;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Identity;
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

        // Identity uses a scoped context; everything else gets short-lived ones that carry the current company.
        services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());
        services.AddScoped<CompanyContextFactory>();
        services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
        AddIdentity(services);
        services.AddSingleton<IAnalysisProgressNotifier, AnalysisProgressNotifier>();

        // Windows-1252 and other legacy code pages used by older Excel/CSV exports.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<LocalFileStorage>();
        services.AddScoped<IFileStorage, CompanyFileStorage>();
        services.AddScoped<ITabularFileReader, TabularFileReader>();

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();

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
        services.AddScoped<IBackgroundJobScheduler, HangfireJobScheduler>();

        return services;
    }

    // Accounts only, no Identity roles: the role lives on the user as Owner or Member of its company.
    private static void AddIdentity(IServiceCollection services)
    {
        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters = string.Empty;
                options.Password.RequiredLength = AccountRules.MinPasswordLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddClaimsPrincipalFactory<CompanyClaimsFactory>();
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = AccountRules.ResetLinkLifetime);
        services.AddMemoryCache();
        services.AddScoped<IAccountService, AccountService>();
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
