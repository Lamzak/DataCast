namespace DataCast.Domain.Common;

// Rows that remember who created them; set on insert from the signed-in user.
public interface IUserOwned
{
    string? UserId { get; set; }
}
