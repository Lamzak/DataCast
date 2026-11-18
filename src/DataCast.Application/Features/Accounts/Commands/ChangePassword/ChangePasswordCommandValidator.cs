using DataCast.Application.Common.Validation;
using FluentValidation;

namespace DataCast.Application.Features.Accounts.Commands.ChangePassword;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(c => c.CurrentPassword)
            .NotEmpty()
            .WithError(AccountErrors.CurrentPasswordWrong);

        RuleFor(c => c.NewPassword).ValidPassword();
    }
}
