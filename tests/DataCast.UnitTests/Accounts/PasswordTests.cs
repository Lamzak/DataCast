using DataCast.Application.Common.Interfaces;
using DataCast.Application.Features.Accounts;
using DataCast.Infrastructure;
using DataCast.Infrastructure.Identity;
using DataCast.UnitTests.Companies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DataCast.UnitTests.Accounts;

// Reset and change password through the app's own Identity setup, on a throwaway database.
public sealed class PasswordTests(CompanyDatabase database) : IClassFixture<CompanyDatabase>, IDisposable
{
    private const string Skip = "Postgres on port 5433 is not running (docker compose up -d).";
    private const string Password = "first-password";

    private ServiceProvider? _services;

    private CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_reset_link_sets_a_new_password_and_unlocks_the_account()
    {
        Assert.SkipUnless(database.Available, Skip);
        var email = await RegisterAsync();
        using var scope = Services.CreateScope();
        var accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = (await users.FindByEmailAsync(email))!;
        await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(5));

        var reset = await accounts.CreatePasswordResetAsync(email, Token);
        var result = await accounts.ResetPasswordAsync(reset!.UserId, reset.Token, "second-password", Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(email, result.Value.Email);
        user = (await users.FindByIdAsync(user.Id))!;
        Assert.True(await users.CheckPasswordAsync(user, "second-password"));
        Assert.False(await users.CheckPasswordAsync(user, Password));
        Assert.False(await users.IsLockedOutAsync(user));
    }

    [Fact]
    public async Task A_second_reset_email_within_minutes_is_not_sent()
    {
        Assert.SkipUnless(database.Available, Skip);
        var email = await RegisterAsync();
        var accounts = Services.CreateScope().ServiceProvider.GetRequiredService<IAccountService>();

        Assert.NotNull(await accounts.CreatePasswordResetAsync(email, Token));
        Assert.Null(await accounts.CreatePasswordResetAsync(email, Token));
        Assert.Null(await accounts.CreatePasswordResetAsync("nobody@example.test", Token));
    }

    [Fact]
    public async Task A_changed_or_used_link_is_refused()
    {
        Assert.SkipUnless(database.Available, Skip);
        var email = await RegisterAsync();
        var accounts = Services.CreateScope().ServiceProvider.GetRequiredService<IAccountService>();
        var reset = (await accounts.CreatePasswordResetAsync(email, Token))!;

        var tampered = await accounts.ResetPasswordAsync(reset.UserId, reset.Token[..^4] + "AAAA", "second-password", Token);
        await accounts.ResetPasswordAsync(reset.UserId, reset.Token, "second-password", Token);
        var reused = await accounts.ResetPasswordAsync(reset.UserId, reset.Token, "third-password", Token);

        Assert.Equal(AccountErrors.ResetLinkInvalid, tampered.FirstError);
        Assert.Equal(AccountErrors.ResetLinkInvalid, reused.FirstError);
    }

    [Fact]
    public async Task Changing_the_password_needs_the_current_one()
    {
        Assert.SkipUnless(database.Available, Skip);
        var email = await RegisterAsync();
        var accounts = Services.CreateScope().ServiceProvider.GetRequiredService<IAccountService>();
        var userId = (await accounts.CreatePasswordResetAsync(email, Token))!.UserId;

        var wrong = await accounts.ChangePasswordAsync(userId, "not-the-password", "second-password", Token);
        var right = await accounts.ChangePasswordAsync(userId, Password, "second-password", Token);

        Assert.Equal(AccountErrors.CurrentPasswordWrong, wrong.FirstError);
        Assert.True(right.IsSuccess);
    }

    [Fact]
    public async Task The_account_keeps_its_language_for_emails()
    {
        Assert.SkipUnless(database.Available, Skip);
        var email = await RegisterAsync("en");
        var accounts = Services.CreateScope().ServiceProvider.GetRequiredService<IAccountService>();
        var reset = (await accounts.CreatePasswordResetAsync(email, Token))!;
        Assert.Equal("en", reset.Language);

        await accounts.SetLanguageAsync(reset.UserId, "sq", Token);
        var changed = await accounts.ChangePasswordAsync(reset.UserId, Password, "second-password", Token);

        Assert.Equal("sq", changed.Value.Language);
    }

    private async Task<string> RegisterAsync(string language = "sq")
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        using var scope = Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IAccountService>().RegisterAsync("Test", email, Password, language, Token);
        Assert.True(result.IsSuccess);
        return email;
    }

    private ServiceProvider Services => _services ??= Build();

    private ServiceProvider Build()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Database"] = database.ConnectionString })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment());
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    public void Dispose() => _services?.Dispose();
}
