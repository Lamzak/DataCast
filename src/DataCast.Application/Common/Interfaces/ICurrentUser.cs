namespace DataCast.Application.Common.Interfaces;

// The signed-in user of this circuit or request, or the company a background job runs for.
public interface ICurrentUser
{
    string? UserId { get; }

    Guid? CompanyId { get; }

    bool IsOwner { get; }
}
