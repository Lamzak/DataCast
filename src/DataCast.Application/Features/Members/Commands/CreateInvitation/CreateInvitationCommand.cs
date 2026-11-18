using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Accounts;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Members.Commands.CreateInvitation;

// The owner invites a colleague by email. The link goes out by email and is also returned once, so the owner can
// send it another way when the email fails; only the token's hash is stored.
// Language is the owner's: the colleague has no account, and so no language, yet.
public sealed record CreateInvitationCommand(string Email, string Language) : ICommand<Result<InvitationCreated>>;

public sealed record InvitationCreated(string Token, bool EmailSent);

public sealed class CreateInvitationCommandHandler(
    ICurrentUser user, IAccountService accounts, IAccountEmails emails, IBaseRepository<Invitation> invitations)
    : ICommandHandler<CreateInvitationCommand, Result<InvitationCreated>>
{
    public async ValueTask<Result<InvitationCreated>> Handle(CreateInvitationCommand command, CancellationToken cancellationToken)
    {
        if (!user.IsOwner)
            return MemberErrors.NotOwner;

        var email = command.Email.Trim();
        if (await accounts.EmailExistsAsync(email, cancellationToken))
            return AccountErrors.EmailTaken;

        // A new link for the same email replaces the earlier open one.
        var earlier = await invitations.ListAsync(
            i => i.Id, i => i.AcceptedAt == null && i.Email.ToLower() == email.ToLower(), cancellationToken: cancellationToken);
        foreach (var id in earlier)
            await invitations.DeleteAsync(id, cancellationToken);

        var token = InvitationTokens.Create();
        await invitations.AddAsync(new Invitation
        {
            Email = email,
            TokenHash = InvitationTokens.Hash(token),
            ExpiresAt = DateTime.UtcNow + AccountRules.InvitationLifetime
        }, cancellationToken);

        var sent = await emails.SendInvitationAsync(email, user.CompanyName ?? string.Empty, token, command.Language, cancellationToken);
        return new InvitationCreated(token, sent);
    }
}
