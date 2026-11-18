using System.Globalization;
using DataCast.Application.Common.Interfaces;
using DataCast.Infrastructure.Email;
using DataCast.Web.Emails;
using DataCast.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.UnitTests.Accounts;

// An email follows the recipient's language, not the language of the page that triggered it.
public sealed class AccountEmailsTests
{
    private readonly CapturingSender _sender = new();

    [Theory]
    [InlineData("en", "sq", "Reset your DataCast password")]
    [InlineData("sq", "en", "Rivendosni fjalëkalimin në DataCast")]
    public async Task The_reset_email_uses_the_account_language(string accountLanguage, string pageLanguage, string subject)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(pageLanguage);
        try
        {
            await Emails().SendPasswordResetAsync("a@example.test", "user-1", "token", accountLanguage, TestContext.Current.CancellationToken);

            Assert.Equal(subject, _sender.Last!.Subject);
            Assert.Contains("http://localhost:5185/account/reset-password/user-1/token", _sender.Last.Text);
            Assert.Equal(pageLanguage, CultureInfo.CurrentUICulture.Name);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    private AccountEmails Emails()
    {
        var factory = new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance);
        var localizer = new StringLocalizer<SharedResource>(factory);
        return new AccountEmails(_sender, localizer, new FixedNavigation(), Options.Create(new EmailOptions()));
    }

    private sealed class CapturingSender : IEmailSender
    {
        public EmailMessage? Last { get; private set; }

        public EmailStatus Status => new(false, "memory", "test");

        public Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            Last = message;
            return Task.FromResult(true);
        }
    }

    private sealed class FixedNavigation : NavigationManager
    {
        public FixedNavigation() => Initialize("http://localhost:5185/", "http://localhost:5185/");
    }
}
