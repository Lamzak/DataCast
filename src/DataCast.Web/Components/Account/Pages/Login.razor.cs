using DataCast.Application.Features.Accounts;
using DataCast.Infrastructure.Identity;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Account.Pages;

public partial class Login
{
    [Inject] private SignInManager<AppUser> SignIn { get; set; } = null!;
    [Inject] private UserManager<AppUser> Users { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    [SupplyParameterFromForm] private LoginInput Input { get; set; } = null!;
    [SupplyParameterFromQuery] private string? ReturnUrl { get; set; }
    [CascadingParameter] private HttpContext HttpContext { get; set; } = null!;

    private IReadOnlyList<string> _errors = [];

    protected override void OnInitialized() => Input ??= new();

    // Five wrong passwords lock the account for a few minutes; the message never says which part was wrong.
    private async Task LoginAsync()
    {
        var email = (Input.Email ?? string.Empty).Trim();
        var result = await SignIn.PasswordSignInAsync(email, Input.Password ?? string.Empty, Input.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            // The app opens in the account's language, on any device.
            if (await Users.FindByEmailAsync(email) is { } user)
                SupportedCultures.SetCookie(HttpContext, SupportedCultures.Supported(user.Language));
            Navigation.NavigateTo(AccountRoutes.LocalOrHome(ReturnUrl));
            return;
        }

        // The form is sent back without the password, so it never travels in a response.
        Input.Password = string.Empty;
        _errors = ResultHandler.Messages(result.IsLockedOut ? AccountErrors.LockedOut : AccountErrors.LoginFailed);
    }

    private sealed class LoginInput
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool RememberMe { get; set; }
    }
}
