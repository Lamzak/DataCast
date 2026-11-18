using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Accounts.Commands.ResetPassword;

// Sets a new password from the emailed link; the owner of the account gets a notice that it changed.
public sealed record ResetPasswordCommand(string UserId, string Token, string Password) : ICommand<Result>;

public sealed class ResetPasswordCommandHandler(IAccountService accounts, IAccountEmails emails)
    : ICommandHandler<ResetPasswordCommand, Result>
{
    public async ValueTask<Result> Handle(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        var reset = await accounts.ResetPasswordAsync(command.UserId, command.Token, command.Password, cancellationToken);
        if (reset.IsFailure)
            return Result.Failure(reset.Errors);

        await emails.SendPasswordChangedAsync(reset.Value.Email, reset.Value.Language, cancellationToken);
        return Result.Success();
    }
}
