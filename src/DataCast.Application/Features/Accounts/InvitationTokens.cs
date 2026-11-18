using System.Security.Cryptography;
using System.Text;

namespace DataCast.Application.Features.Accounts;

public sealed record InvitationInfo(string CompanyName, string Email, DateTime ExpiresAt);

// The token is already safe to put in a link.
public sealed record PasswordReset(string UserId, string Email, string Language, string Token);

// Where and in which language to tell someone about their account.
public sealed record AccountContact(string Email, string Language);

// The link carries a random token; the database keeps only its SHA-256 hash.
public static class InvitationTokens
{
    public static string Create() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
