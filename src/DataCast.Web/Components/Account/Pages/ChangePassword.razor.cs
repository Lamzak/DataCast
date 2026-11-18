using DataCast.Application.Features.Accounts.Commands.ChangePassword;
using DataCast.Infrastructure.Identity;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Account.Pages;

// Server-rendered like the other account pages, so the new cookie can be written right after the change.
public partial class ChangePassword
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private UserManager<AppUser> Users { get; set; } = null!;
    [Inject] private SignInManager<AppUser> SignIn { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    [CascadingParameter] private HttpContext HttpContext { get; set; } = null!;

    [SupplyParameterFromForm] private ChangeInput Input { get; set; } = null!;

    private IReadOnlyList<string> _errors = [];
    private bool _done;

    protected override void OnInitialized() => Input ??= new();

    private async Task ChangeAsync()
    {
        var result = await Sender.Send(new ChangePasswordCommand(Input.CurrentPassword ?? string.Empty, Input.NewPassword ?? string.Empty));
        _errors = ResultHandler.Messages(result);
        Input.CurrentPassword = string.Empty;
        Input.NewPassword = string.Empty;
        if (result.IsFailure)
            return;

        // The password change renewed the security stamp: this browser gets a new cookie, other sessions are signed out.
        if (await Users.GetUserAsync(HttpContext.User) is { } user)
            await SignIn.RefreshSignInAsync(user);
        _done = true;
    }

    private sealed class ChangeInput
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }
}
