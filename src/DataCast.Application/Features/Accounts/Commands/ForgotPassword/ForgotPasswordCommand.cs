using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Accounts.Commands.ForgotPassword;

// Emails a reset link. Always succeeds, so the form never tells anyone which emails have an account.
public sealed record ForgotPasswordCommand(string Email) : ICommand<Result>;

public sealed class ForgotPasswordCommandHandler(IAccountService accounts, IAccountEmails emails)
    : ICommandHandler<ForgotPasswordCommand, Result>
{
    public async ValueTask<Result> Handle(ForgotPasswordCommand command, CancellationToken cancellationToken)
    {
        var reset = await accounts.CreatePasswordResetAsync(command.Email.Trim(), cancellationToken);
        if (reset is not null)
            await emails.SendPasswordResetAsync(reset.Email, reset.UserId, reset.Token, reset.Language, cancellationToken);

        return Result.Success();
    }
}
