using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Members.Commands.RevokeInvitation;

// Deletes an open invitation, so its link stops working.
public sealed record RevokeInvitationCommand(Guid Id) : ICommand<Result>;

public sealed class RevokeInvitationCommandHandler(ICurrentUser user, IBaseRepository<Invitation> invitations)
    : ICommandHandler<RevokeInvitationCommand, Result>
{
    public async ValueTask<Result> Handle(RevokeInvitationCommand command, CancellationToken cancellationToken)
    {
        if (!user.IsOwner)
            return MemberErrors.NotOwner;

        return await invitations.DeleteAsync(command.Id, cancellationToken)
            ? Result.Success()
            : MemberErrors.InvitationNotFound;
    }
}
