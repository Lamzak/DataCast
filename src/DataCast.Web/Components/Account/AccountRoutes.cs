using DataCast.Web.Common;

namespace DataCast.Web.Components.Account;

public static class AccountRoutes
{
    public const string Login = "/account/login";
    public const string Register = "/account/register";
    public const string Logout = "/account/logout";
    public const string Join = "/account/join";
    public const string ForgotPassword = "/account/forgot-password";
    public const string ResetPassword = "/account/reset-password";
    public const string ChangePassword = "/account/password";

    public static readonly TimeSpan RevalidationInterval = TimeSpan.FromMinutes(5);

    public static string LocalOrHome(string? returnUrl) => LocalUrls.IsLocalPath(returnUrl) ? returnUrl! : "/";

    public static string LoginFor(string returnUrl) => $"{Login}?returnUrl={Uri.EscapeDataString(returnUrl)}";
}
