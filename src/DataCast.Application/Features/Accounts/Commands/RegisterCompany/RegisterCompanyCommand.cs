using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Accounts.Commands.RegisterCompany;

// Sign-up: a new company with the person signing up as its owner. Returns the user id to sign in.
// Language is the page's language; the account's emails use it.
public sealed record RegisterCompanyCommand(string CompanyName, string Email, string Password, string Language) : ICommand<Result<string>>;

public sealed class RegisterCompanyCommandHandler(IAccountService accounts)
    : ICommandHandler<RegisterCompanyCommand, Result<string>>
{
    public async ValueTask<Result<string>> Handle(RegisterCompanyCommand command, CancellationToken cancellationToken) =>
        await accounts.RegisterAsync(command.CompanyName.Trim(), command.Email.Trim(), command.Password, command.Language, cancellationToken);
}
