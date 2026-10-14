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
            Background = "#F5F5FB"
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#818CF8",
            Background = "#0B1120",
            Surface = "#111827"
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
