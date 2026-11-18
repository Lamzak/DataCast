using System.Globalization;
using DataCast.Application.Common.Interfaces;
using DataCast.Infrastructure.Email;
using DataCast.Web.Common;
using DataCast.Web.Components.Account;
using DataCast.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace DataCast.Web.Emails;

// Written in the recipient's language (the account's, or the owner's for an invitation), whatever the page shows.
internal sealed class AccountEmails(
    IEmailSender sender,
    IStringLocalizer<SharedResource> l,
    NavigationManager navigation,
    IOptions<EmailOptions> options)
    : IAccountEmails
{
    public Task<bool> SendInvitationAsync(string email, string companyName, string token, string language, CancellationToken cancellationToken) =>
        SendAsync(language, cancellationToken, () => Render(email, l["Email_Invite_Subject", companyName],
            [l["Email_Invite_Body", companyName]], l["Email_Invite_Button"], $"{AccountRoutes.Join}/{token}", l["Email_Invite_Expiry"]));

    public Task<bool> SendPasswordResetAsync(string email, string userId, string token, string language, CancellationToken cancellationToken) =>
        SendAsync(language, cancellationToken, () => Render(email, l["Email_Reset_Subject"],
            [l["Email_Reset_Body"]], l["Email_Reset_Button"], $"{AccountRoutes.ResetPassword}/{Uri.EscapeDataString(userId)}/{token}",
            l["Email_Reset_Expiry"]));

    public Task<bool> SendPasswordChangedAsync(string email, string language, CancellationToken cancellationToken) =>
        SendAsync(language, cancellationToken, () => Render(email, l["Email_Changed_Subject"],
            [l["Email_Changed_Body"]], null, null, l["Email_Changed_Warning"]));

    // The localizer reads the current UI culture, so it is switched only while the text is written.
    private Task<bool> SendAsync(string language, CancellationToken cancellationToken, Func<EmailMessage> write)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(SupportedCultures.Supported(language));
        EmailMessage message;
        try
        {
            message = write();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        return sender.SendAsync(message, cancellationToken);
    }

    private EmailMessage Render(string to, string subject, IReadOnlyList<string> paragraphs, string? buttonText, string? path, string note) =>
        EmailLayout.Render(to, subject, subject, paragraphs, buttonText, path is null ? null : Absolute(path),
            l["Email_LinkFallback"], note, l["Email_Footer"]);

    // A configured address wins, so links stay right behind a proxy; otherwise the address the user is on.
    private string Absolute(string path)
    {
        var baseUrl = string.IsNullOrWhiteSpace(options.Value.LinkBaseUrl) ? navigation.BaseUri : options.Value.LinkBaseUrl;
        return new Uri(new Uri(baseUrl.TrimEnd('/') + "/"), path.TrimStart('/')).ToString();
    }
}
