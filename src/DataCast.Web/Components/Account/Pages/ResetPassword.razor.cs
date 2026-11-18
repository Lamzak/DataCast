using DataCast.Application.Features.Accounts.Commands.ResetPassword;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Account.Pages;

// The page the reset email links to. Not signed in afterwards: the person signs in with the new password.
public partial class ResetPassword
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    [Parameter] public string UserId { get; set; } = string.Empty;
    [Parameter] public string Token { get; set; } = string.Empty;

    [SupplyParameterFromForm] private ResetInput Input { get; set; } = null!;

    private IReadOnlyList<string> _errors = [];
    private bool _done;

    protected override void OnInitialized() => Input ??= new();

    private async Task ResetAsync()
    {
        var result = await Sender.Send(new ResetPasswordCommand(UserId, Token, Input.Password ?? string.Empty));
        _errors = ResultHandler.Messages(result);
        _done = result.IsSuccess;

        // The form is sent back without the password, so it never travels in a response.
        Input.Password = string.Empty;
    }

    private sealed class ResetInput
    {
        public string Password { get; set; } = string.Empty;
    }
}
