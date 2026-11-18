namespace DataCast.Application.Common.Interfaces;

public sealed record EmailMessage(string To, string Subject, string Html, string Text);

// Where emails go: an SMTP server, or .eml files in a folder while developing.
public sealed record EmailStatus(bool UsesSmtp, string Target, string From);

public interface IEmailSender
{
    EmailStatus Status { get; }

    // False when the email could not be sent; the failure is logged, never thrown.
    Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
