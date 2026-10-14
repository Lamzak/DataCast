using MudBlazor;

namespace DataCast.Web.Components.Layout;

// One accent color across light and dark palettes.
public static class AppTheme
{
    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#4F46E5",
            AppbarBackground = "#FFFFFF",
            AppbarText = "#374151",
            Background = "#F8FAFC",
            DrawerBackground = "#FFFFFF"
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#818CF8",
            AppbarBackground = "#111827",
            Background = "#0B1120",
            Surface = "#111827",
            DrawerBackground = "#111827"
        },
        Typography = new Typography
        {
            Default = new DefaultTypography
            {
                FontFamily = ["Inter", "Helvetica", "Arial", "sans-serif"]
            }
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "8px"
        }
    };
}
