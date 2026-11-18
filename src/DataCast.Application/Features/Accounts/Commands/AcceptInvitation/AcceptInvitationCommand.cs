using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Accounts.Commands.AcceptInvitation;

// A colleague opens the invitation link and sets a password; the email comes from the invitation.
public sealed record AcceptInvitationCommand(string Token, string Password, string Language) : ICommand<Result<string>>;

public sealed class AcceptInvitationCommandHandler(IAccountService accounts)
    : ICommandHandler<AcceptInvitationCommand, Result<string>>
{
    public async ValueTask<Result<string>> Handle(AcceptInvitationCommand command, CancellationToken cancellationToken) =>
        await accounts.AcceptInvitationAsync(command.Token, command.Password, command.Language, cancellationToken);
}
