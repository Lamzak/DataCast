using System.Globalization;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Features.Settings.Queries.GetAiStatus;
using DataCast.Application.Features.Settings.Queries.GetEmailStatus;
using DataCast.Web.Common;
using DataCast.Web.Resources;
using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages;

public partial class Settings
{
    [Inject] private ISender Sender { get; set; } = null!;
    [Inject] private ResultHandler ResultHandler { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;

    private readonly string _culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    private IReadOnlyList<AiRoleStatus>? _statuses;
    private EmailStatus? _email;
    private bool _checking;

    protected override async Task OnInitializedAsync()
    {
        var email = await Sender.Send(new GetEmailStatusQuery());
        if (ResultHandler.Handle(email))
            _email = email.Value;

        await CheckAsync();
    }

    private async Task CheckAsync()
    {
        _checking = true;
        try
        {
            var result = await Sender.Send(new GetAiStatusQuery());
            if (ResultHandler.Handle(result))
                _statuses = result.Value;
        }
        finally
        {
            _checking = false;
        }
    }

    private void SetCulture(string culture) =>
        Navigation.NavigateTo($"culture/{culture}?redirectUri={Uri.EscapeDataString("/settings")}", forceLoad: true);

    private static bool IsLocal(string endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.IsLoopback;
}
