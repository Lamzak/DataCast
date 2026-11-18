using DataCast.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace DataCast.Web.Components.Layout;

public partial class MainLayout : IDisposable
{
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    private MudThemeProvider _themeProvider = null!;
    private bool _isDarkMode;
    private bool _sidebarCollapsed = true;
    private bool _drawerOpen;

    protected override void OnInitialized() => Navigation.LocationChanged += OnLocationChanged;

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

    private void OpenDrawer() => _drawerOpen = true;

    private void CloseDrawer() => _drawerOpen = false;

    // The phone menu also closes when the page changes another way, e.g. the back button.
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        if (!_drawerOpen)
            return;

        _drawerOpen = false;
        _ = InvokeAsync(StateHasChanged);
    }

    private void ToggleDarkMode() => _isDarkMode = !_isDarkMode;

    private void SetCulture(string culture)
    {
        var redirectUri = "/" + Navigation.ToBaseRelativePath(Navigation.Uri);
        Navigation.NavigateTo($"culture/{culture}?redirectUri={Uri.EscapeDataString(redirectUri)}", forceLoad: true);
    }

    public void Dispose() => Navigation.LocationChanged -= OnLocationChanged;
}
