namespace DataCast.Application.Common.Interfaces;

// The account emails, written in the given language ("sq" or "en"); the Web layer writes the text and builds the links.
public interface IAccountEmails
{
    Task<bool> SendInvitationAsync(string email, string companyName, string token, string language, CancellationToken cancellationToken);

    Task<bool> SendPasswordResetAsync(string email, string userId, string token, string language, CancellationToken cancellationToken);

    Task<bool> SendPasswordChangedAsync(string email, string language, CancellationToken cancellationToken);
}
