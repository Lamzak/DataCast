using DataCast.Application.Features.Accounts;
using FluentValidation;

namespace DataCast.Application.Features.Members.Commands.CreateInvitation;

public sealed class CreateInvitationCommandValidator : AbstractValidator<CreateInvitationCommand>
{
    public CreateInvitationCommandValidator()
    {
        RuleFor(c => c.Email).ValidEmail();
    }
}
