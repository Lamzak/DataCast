using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Accounts.Commands.ChangePassword;

// The signed-in user changes their own password; they get an email that it changed.
public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : ICommand<Result>;

public sealed class ChangePasswordCommandHandler(ICurrentUser user, IAccountService accounts, IAccountEmails emails)
    : ICommandHandler<ChangePasswordCommand, Result>
{
    public async ValueTask<Result> Handle(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId)
            return AccountErrors.CurrentPasswordWrong;

        var changed = await accounts.ChangePasswordAsync(userId, command.CurrentPassword, command.NewPassword, cancellationToken);
        if (changed.IsFailure)
            return Result.Failure(changed.Errors);

        await emails.SendPasswordChangedAsync(changed.Value.Email, changed.Value.Language, cancellationToken);
        return Result.Success();
    }
}
