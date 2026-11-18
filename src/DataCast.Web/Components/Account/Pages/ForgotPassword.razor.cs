using DataCast.Application.Features.Accounts.Commands.ForgotPassword;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Account.Pages;

// The answer is the same whether or not the email has an account.
public partial class ForgotPassword
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    [SupplyParameterFromForm] private ForgotInput Input { get; set; } = null!;

    private IReadOnlyList<string> _errors = [];
    private bool _sent;

    protected override void OnInitialized() => Input ??= new();

    private async Task SendAsync()
    {
        var result = await Sender.Send(new ForgotPasswordCommand(Input.Email ?? string.Empty));
        _errors = ResultHandler.Messages(result);
        _sent = result.IsSuccess;
    }

    private sealed class ForgotInput
    {
        public string Email { get; set; } = string.Empty;
    }
}
