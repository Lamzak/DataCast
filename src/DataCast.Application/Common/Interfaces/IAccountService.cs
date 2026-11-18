using DataCast.Application.Common.Results;
using DataCast.Application.Features.Accounts;
using DataCast.Application.Features.Members;

namespace DataCast.Application.Common.Interfaces;

// User accounts live in ASP.NET Core Identity; this keeps it out of the Application layer.
public interface IAccountService
{
    // Creates the company and its owner; returns the new user's id.
    Task<Result<string>> RegisterAsync(string companyName, string email, string password, CancellationToken cancellationToken);

    // Creates a member for the invitation's email and uses up the invitation; returns the new user's id.
    Task<Result<string>> AcceptInvitationAsync(string token, string password, CancellationToken cancellationToken);

    // An open invitation (not used, not expired) for the join page, or null.
    Task<InvitationInfo?> FindInvitationAsync(string token, CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

    Task<IReadOnlyList<MemberDto>> ListMembersAsync(Guid companyId, CancellationToken cancellationToken);

    // Removes a member of the company (never an owner); false when there is no such member.
    Task<bool> RemoveMemberAsync(Guid companyId, string userId, CancellationToken cancellationToken);
}
