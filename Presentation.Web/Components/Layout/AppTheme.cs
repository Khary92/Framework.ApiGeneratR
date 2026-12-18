using MudBlazor;

namespace Presentation.Web.Components.Layout;

public static class AppTheme
{
    private static readonly string[] FontFamily = ["Inter", "Segoe UI", "Roboto", "Helvetica", "Arial", "sans-serif"];

    public static MudTheme Create()
    {
        return new MudTheme
        {
            PaletteLight = new PaletteLight
            {
                Primary = "#6a1b9a",
                Secondary = "#0091ea",
                Tertiary = "#3949ab",
                Background = "#f5f6fb",
                BackgroundGray = "#eef0f7",
                Surface = "#ffffff",
                AppbarBackground = "rgba(255,255,255,0.72)",
                AppbarText = "#1f2340",
                DrawerBackground = "#ffffff",
                DrawerText = "#4b5070",
                DrawerIcon = "#4b5070",
                TextPrimary = "#1f2340",
                TextSecondary = "#6b7090",
                LinesDefault = "#e4e6f0",
                Divider = "#e4e6f0",
                Success = "#16a34a",
                Warning = "#f59e0b",
                Error = "#ef4444",
                Info = "#3b82f6"
            },
            PaletteDark = new PaletteDark
            {
                Primary = "#ba68c8",
                Secondary = "#00b0ff",
                Tertiary = "#7986cb",
                Black = "#07070d",
                Background = "#0b0b14",
                BackgroundGray = "#10101c",
                Surface = "#141424",
                AppbarBackground = "rgba(11,11,20,0.72)",
                AppbarText = "#e6e6f5",
                DrawerBackground = "#0e0e1a",
                DrawerText = "#a3a3c2",
                DrawerIcon = "#a3a3c2",
                TextPrimary = "#e6e6f5",
                TextSecondary = "#9a9ab8",
                TextDisabled = "#ffffff40",
                ActionDefault = "#a3a3c2",
                ActionDisabled = "#ffffff4d",
                ActionDisabledBackground = "#ffffff14",
                LinesDefault = "#25253a",
                LinesInputs = "#33334d",
                TableLines = "#25253a",
                Divider = "#22223a",
                OverlayDark = "#05050acc",
                Success = "#34d399",
                Warning = "#fbbf24",
                Error = "#fb7185",
                Info = "#60a5fa"
            },
            Typography = new Typography
            {
                Default = new DefaultTypography { FontFamily = FontFamily },
                H3 = new H3Typography { FontFamily = FontFamily, FontWeight = "800", LetterSpacing = "-0.03em" },
                H4 = new H4Typography { FontFamily = FontFamily, FontWeight = "700", LetterSpacing = "-0.02em" },
                H5 = new H5Typography { FontFamily = FontFamily, FontWeight = "700", LetterSpacing = "-0.01em" },
                H6 = new H6Typography { FontFamily = FontFamily, FontWeight = "600" },
                Button = new ButtonTypography { FontFamily = FontFamily, FontWeight = "600", TextTransform = "none" }
            },
            LayoutProperties = new LayoutProperties
            {
                DefaultBorderRadius = "12px",
                AppbarHeight = "64px",
                DrawerWidthLeft = "248px"
            }
        };
    }
}
