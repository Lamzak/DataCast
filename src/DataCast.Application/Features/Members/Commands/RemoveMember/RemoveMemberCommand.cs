using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Members.Commands.RemoveMember;

// Deletes a colleague's account; what they created stays with the company.
public sealed record RemoveMemberCommand(string UserId) : ICommand<Result>;

public sealed class RemoveMemberCommandHandler(ICurrentUser user, IAccountService accounts)
    : ICommandHandler<RemoveMemberCommand, Result>
{
    public async ValueTask<Result> Handle(RemoveMemberCommand command, CancellationToken cancellationToken)
    {
        if (!user.IsOwner || user.CompanyId is not { } companyId)
            return MemberErrors.NotOwner;
        if (command.UserId == user.UserId)
            return MemberErrors.CannotRemoveSelf;

        return await accounts.RemoveMemberAsync(companyId, command.UserId, cancellationToken)
            ? Result.Success()
            : MemberErrors.NotFound;
    }
}
