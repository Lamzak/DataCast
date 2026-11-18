namespace DataCast.Application.Common.Interfaces;

// The account emails in the UI language; the Web layer writes the text and builds the links.
public interface IAccountEmails
{
    Task<bool> SendInvitationAsync(string email, string companyName, string token, CancellationToken cancellationToken);

    Task<bool> SendPasswordResetAsync(string email, string userId, string token, CancellationToken cancellationToken);

    Task<bool> SendPasswordChangedAsync(string email, CancellationToken cancellationToken);
}
