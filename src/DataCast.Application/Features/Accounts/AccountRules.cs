using DataCast.Application.Common.Validation;
using FluentValidation;

namespace DataCast.Application.Features.Accounts;

public static class AccountRules
{
    public const int MinPasswordLength = 8;
    public const int MaxCompanyNameLength = 200;
    public const int MaxEmailLength = 256;
    public static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);
    public static readonly TimeSpan ResetLinkLifetime = TimeSpan.FromHours(2);

    // One reset email per account in this window, so the form cannot be used to flood someone's inbox.
    public static readonly TimeSpan ResetEmailInterval = TimeSpan.FromMinutes(2);

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(IsEmail).WithError(AccountErrors.EmailInvalid);

    public static IRuleBuilderOptions<T, string> ValidPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(password => password is not null && password.Length >= MinPasswordLength)
            .WithError(AccountErrors.PasswordTooShort);

    // One "@" with text on both sides and no spaces; the real check is that the colleague can sign in.
    internal static bool IsEmail(string? email)
    {
        var value = email?.Trim();
        if (string.IsNullOrEmpty(value) || value.Length > MaxEmailLength || value.Any(char.IsWhiteSpace))
            return false;

        var at = value.IndexOf('@');
        return at > 0 && at == value.LastIndexOf('@') && at < value.Length - 1;
    }
}
