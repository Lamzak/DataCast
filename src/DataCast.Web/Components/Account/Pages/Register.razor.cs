using DataCast.Application.Features.Accounts.Commands.RegisterCompany;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Account.Pages;

public partial class Register
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private AccountSignIn AccountSignIn { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    [SupplyParameterFromForm] private RegisterInput Input { get; set; } = null!;

    private IReadOnlyList<string> _errors = [];

    protected override void OnInitialized() => Input ??= new();

    private async Task RegisterAsync()
    {
        var result = await Sender.Send(new RegisterCompanyCommand(Input.CompanyName, Input.Email, Input.Password, SupportedCultures.Current));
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

    private sealed class RegisterInput
    {
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
