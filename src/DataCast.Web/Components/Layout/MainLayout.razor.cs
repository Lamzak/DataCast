using DataCast.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Components.Layout;

public partial class MainLayout
{
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    private MudThemeProvider _themeProvider = null!;
    private bool _isDarkMode;
    private bool _sidebarCollapsed = true;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        _isDarkMode = await _themeProvider.GetSystemDarkModeAsync();
        StateHasChanged();
    }

    // Clicking the empty part of the floating rail expands it; nav links stop propagation.
    private void ExpandFromRail()
    {
        if (_sidebarCollapsed)
            _sidebarCollapsed = false;
    }

    private void ToggleSidebar() => _sidebarCollapsed = !_sidebarCollapsed;

    private void ToggleDarkMode() => _isDarkMode = !_isDarkMode;

    private void SetCulture(string culture)
    {
        var redirectUri = "/" + Navigation.ToBaseRelativePath(Navigation.Uri);
        Navigation.NavigateTo($"culture/{culture}?redirectUri={Uri.EscapeDataString(redirectUri)}", forceLoad: true);
    }
}
