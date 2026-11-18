using DataCast.Application.Common.Results;

namespace DataCast.Application.Features.Members;

// Codes double as resource keys in the UI ("Error_" + code with dots replaced).
public static class MemberErrors
{
    public static readonly Error NotOwner =
        Error.Failure("Member.NotOwner", "Only the company owner can manage members.");

    public static readonly Error NotFound =
        Error.NotFound("Member.NotFound", "This member was not found.");

    public static readonly Error CannotRemoveSelf =
        Error.Validation("Member.CannotRemoveSelf", "You cannot remove your own account.");

    public static readonly Error InvitationNotFound =
        Error.NotFound("Member.InvitationNotFound", "This invitation was not found.");
}
