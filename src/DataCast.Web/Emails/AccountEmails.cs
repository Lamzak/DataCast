using DataCast.Application.Common.Interfaces;
using DataCast.Infrastructure.Email;
using DataCast.Web.Components.Account;
using DataCast.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace DataCast.Web.Emails;

// Written in the language of the person who triggers the email (the owner for an invitation).
internal sealed class AccountEmails(
    IEmailSender sender,
    IStringLocalizer<SharedResource> l,
    NavigationManager navigation,
    IOptions<EmailOptions> options)
    : IAccountEmails
{
    public Task<bool> SendInvitationAsync(string email, string companyName, string token, CancellationToken cancellationToken) =>
        SendAsync(email, l["Email_Invite_Subject", companyName], l["Email_Invite_Subject", companyName],
            [l["Email_Invite_Body", companyName]], l["Email_Invite_Button"], $"{AccountRoutes.Join}/{token}",
            l["Email_Invite_Expiry"], cancellationToken);

    public Task<bool> SendPasswordResetAsync(string email, string userId, string token, CancellationToken cancellationToken) =>
        SendAsync(email, l["Email_Reset_Subject"], l["Email_Reset_Subject"],
            [l["Email_Reset_Body"]], l["Email_Reset_Button"], $"{AccountRoutes.ResetPassword}/{Uri.EscapeDataString(userId)}/{token}",
            l["Email_Reset_Expiry"], cancellationToken);

    public Task<bool> SendPasswordChangedAsync(string email, CancellationToken cancellationToken) =>
        SendAsync(email, l["Email_Changed_Subject"], l["Email_Changed_Subject"],
            [l["Email_Changed_Body"]], null, null, l["Email_Changed_Warning"], cancellationToken);

    private Task<bool> SendAsync(
        string to, string subject, string heading, IReadOnlyList<string> paragraphs,
        string? buttonText, string? path, string note, CancellationToken cancellationToken)
    {
        var link = path is null ? null : Absolute(path);
        var message = EmailLayout.Render(
            to, subject, heading, paragraphs, buttonText, link, l["Email_LinkFallback"], note, l["Email_Footer"]);
        return sender.SendAsync(message, cancellationToken);
    }

    // A configured address wins, so links stay right behind a proxy; otherwise the address the user is on.
    private string Absolute(string path)
    {
        var baseUrl = string.IsNullOrWhiteSpace(options.Value.LinkBaseUrl) ? navigation.BaseUri : options.Value.LinkBaseUrl;
        return new Uri(new Uri(baseUrl.TrimEnd('/') + "/"), path.TrimStart('/')).ToString();
    }
}
