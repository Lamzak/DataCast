using DataCast.Application.Common.Validation;
using FluentValidation;

namespace DataCast.Application.Features.Accounts.Commands.AcceptInvitation;

public sealed class AcceptInvitationCommandValidator : AbstractValidator<AcceptInvitationCommand>
{
    public AcceptInvitationCommandValidator()
    {
        RuleFor(c => c.Token)
            .NotEmpty()
            .WithError(AccountErrors.InvitationInvalid);

        RuleFor(c => c.Password).ValidPassword();
    }
}
