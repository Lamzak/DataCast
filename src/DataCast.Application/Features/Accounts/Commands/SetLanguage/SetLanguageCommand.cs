using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Accounts.Commands.SetLanguage;

// Switching the language while signed in also changes the language of the account's emails.
// Without a signed-in user there is no account to update, and only the page language changes.
public sealed record SetLanguageCommand(string Language) : ICommand<Result>;

public sealed class SetLanguageCommandHandler(ICurrentUser user, IAccountService accounts)
    : ICommandHandler<SetLanguageCommand, Result>
{
    public async ValueTask<Result> Handle(SetLanguageCommand command, CancellationToken cancellationToken)
    {
        if (user.UserId is { } userId)
            await accounts.SetLanguageAsync(userId, command.Language, cancellationToken);
        return Result.Success();
    }
}
