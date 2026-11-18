using DataCast.Application.Common.Results;

namespace DataCast.Application.Features.Accounts;

// Codes double as resource keys in the UI ("Error_" + code with dots replaced).
public static class AccountErrors
{
    public static readonly Error CompanyNameRequired =
        Error.Validation("Account.CompanyNameRequired", "Enter the company name.");

    public static readonly Error CompanyNameTooLong =
        Error.Validation("Account.CompanyNameTooLong", "The company name can be at most 200 characters.");

    public static readonly Error EmailInvalid =
        Error.Validation("Account.EmailInvalid", "Enter a valid email address.");

    public static readonly Error EmailTaken =
        Error.Conflict("Account.EmailTaken", "An account with this email already exists.");

    public static readonly Error PasswordTooShort =
        Error.Validation("Account.PasswordTooShort", "The password must have at least 8 characters.");

    public static readonly Error PasswordRejected =
        Error.Validation("Account.PasswordRejected", "This password cannot be used. Choose another one.");

    public static readonly Error InvitationInvalid =
        Error.NotFound("Account.InvitationInvalid", "This invitation link is not valid any more. Ask for a new one.");

    public static readonly Error ResetLinkInvalid =
        Error.Validation("Account.ResetLinkInvalid", "This link is not valid any more. Ask for a new one.");

    public static readonly Error CurrentPasswordWrong =
        Error.Validation("Account.CurrentPasswordWrong", "The current password is not correct.");

    public static readonly Error LoginFailed =
        Error.Validation("Account.LoginFailed", "The email or password is not correct.");

    public static readonly Error LockedOut =
        Error.Failure("Account.LockedOut", "Too many failed attempts. Try again in a few minutes.");
}
