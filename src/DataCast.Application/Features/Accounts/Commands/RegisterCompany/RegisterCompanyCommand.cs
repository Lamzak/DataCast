using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Accounts.Commands.RegisterCompany;

// Sign-up: a new company with the person signing up as its owner. Returns the user id to sign in.
public sealed record RegisterCompanyCommand(string CompanyName, string Email, string Password) : ICommand<Result<string>>;

public sealed class RegisterCompanyCommandHandler(IAccountService accounts)
    : ICommandHandler<RegisterCompanyCommand, Result<string>>
{
    public async ValueTask<Result<string>> Handle(RegisterCompanyCommand command, CancellationToken cancellationToken) =>
        await accounts.RegisterAsync(command.CompanyName.Trim(), command.Email.Trim(), command.Password, cancellationToken);
}
