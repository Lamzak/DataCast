using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Results;
using Mediator;

namespace DataCast.Application.Features.Accounts.Queries.GetInvitation;

// What the join page shows before the colleague sets a password.
public sealed record GetInvitationQuery(string Token) : IQuery<Result<InvitationInfo>>;

public sealed class GetInvitationQueryHandler(IAccountService accounts)
    : IQueryHandler<GetInvitationQuery, Result<InvitationInfo>>
{
    public async ValueTask<Result<InvitationInfo>> Handle(GetInvitationQuery query, CancellationToken cancellationToken)
    {
        var invitation = string.IsNullOrWhiteSpace(query.Token)
            ? null
            : await accounts.FindInvitationAsync(query.Token, cancellationToken);
        return invitation is null ? AccountErrors.InvitationInvalid : invitation;
    }
}
