using DataCast.Domain.Enums;

namespace DataCast.Application.Features.Members;

public sealed record MemberDto(string UserId, string Email, CompanyRole Role, DateTime JoinedAt);

public sealed record InvitationDto(Guid Id, string Email, DateTime CreatedAt, DateTime ExpiresAt);

// IsOwner decides whether the page shows invite and remove buttons; the handlers check it again.
public sealed record MembersDto(IReadOnlyList<MemberDto> Members, IReadOnlyList<InvitationDto> Invitations, string? CurrentUserId, bool IsOwner);
