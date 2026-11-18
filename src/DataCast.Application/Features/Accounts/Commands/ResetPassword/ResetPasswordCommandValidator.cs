using DataCast.Application.Common.Validation;
using FluentValidation;

namespace DataCast.Application.Features.Accounts.Commands.ResetPassword;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(c => c.UserId)
            .NotEmpty()
            .WithError(AccountErrors.ResetLinkInvalid);

        RuleFor(c => c.Token)
            .NotEmpty()
            .WithError(AccountErrors.ResetLinkInvalid);

        RuleFor(c => c.Password).ValidPassword();
    }
}
