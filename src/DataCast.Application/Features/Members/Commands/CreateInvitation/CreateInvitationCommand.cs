using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Accounts;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Members.Commands.CreateInvitation;

// The owner invites a colleague by email. Returns the token for the link; it is shown once and never stored.
public sealed record CreateInvitationCommand(string Email) : ICommand<Result<string>>;

public sealed class CreateInvitationCommandHandler(ICurrentUser user, IAccountService accounts, IBaseRepository<Invitation> invitations)
    : ICommandHandler<CreateInvitationCommand, Result<string>>
{
    public async ValueTask<Result<string>> Handle(CreateInvitationCommand command, CancellationToken cancellationToken)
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

        return token;
    }
}
