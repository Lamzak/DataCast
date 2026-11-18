using DataCast.Application.Features.Accounts;
using DataCast.Application.Features.Accounts.Commands.AcceptInvitation;
using DataCast.Application.Features.Accounts.Queries.GetInvitation;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Account.Pages;

// The page an invitation link opens: the email is fixed by the invitation, the colleague only sets a password.
public partial class Join
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private AccountSignIn AccountSignIn { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    [Parameter] public string Token { get; set; } = string.Empty;

    [SupplyParameterFromForm] private JoinInput Input { get; set; } = null!;

    private InvitationInfo? _invitation;
    private IReadOnlyList<string> _errors = [];

    protected override async Task OnInitializedAsync()
    {
        Input ??= new();
        var invitation = await Sender.Send(new GetInvitationQuery(Token));
        _invitation = invitation.IsSuccess ? invitation.Value : null;
        _errors = ResultHandler.Messages(invitation);
    }

    private async Task JoinAsync()
    {
        if (_invitation is null)
            return;

        var result = await Sender.Send(new AcceptInvitationCommand(Token, Input.Password, SupportedCultures.Current));
        _errors = ResultHandler.Messages(result);
        if (result.IsFailure)
        {
            // The form is sent back without the password, so it never travels in a response.
            Input.Password = string.Empty;
            return;
        }

        await AccountSignIn.SignInAsync(result.Value);
        Navigation.NavigateTo("/");
    }

    private sealed class JoinInput
    {
        public string Password { get; set; } = string.Empty;
    }
}
