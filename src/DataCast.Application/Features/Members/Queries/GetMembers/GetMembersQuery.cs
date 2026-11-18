using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using DataCast.Domain.Entities;
using Mediator;

namespace DataCast.Application.Features.Members.Queries.GetMembers;

// The company's accounts and its open invitations.
public sealed record GetMembersQuery : IQuery<Result<MembersDto>>;

public sealed class GetMembersQueryHandler(ICurrentUser user, IAccountService accounts, IBaseRepository<Invitation> invitations)
    : IQueryHandler<GetMembersQuery, Result<MembersDto>>
{
    public async ValueTask<Result<MembersDto>> Handle(GetMembersQuery query, CancellationToken cancellationToken)
    {
        if (user.CompanyId is not { } companyId)
            return MemberErrors.NotOwner;

        var members = await accounts.ListMembersAsync(companyId, cancellationToken);
        var now = DateTime.UtcNow;
        var open = await invitations.ListAsync(
            i => new InvitationDto(i.Id, i.Email, i.CreatedAt, i.ExpiresAt),
            i => i.AcceptedAt == null && i.ExpiresAt > now,
            q => q.OrderByDescending(i => i.CreatedAt),
            cancellationToken);

        return new MembersDto(members, open, user.UserId, user.IsOwner);
    }
}
