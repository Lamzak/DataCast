using DataCast.Application.Common.Validation;
using FluentValidation;

namespace DataCast.Application.Features.Accounts.Commands.RegisterCompany;

public sealed class RegisterCompanyCommandValidator : AbstractValidator<RegisterCompanyCommand>
{
    public RegisterCompanyCommandValidator()
    {
        RuleFor(c => c.CompanyName)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithError(AccountErrors.CompanyNameRequired);

        RuleFor(c => c.CompanyName)
            .Must(name => name is null || name.Trim().Length <= AccountRules.MaxCompanyNameLength)
            .WithError(AccountErrors.CompanyNameTooLong);

        RuleFor(c => c.Email).ValidEmail();
        RuleFor(c => c.Password).ValidPassword();
    }
}
