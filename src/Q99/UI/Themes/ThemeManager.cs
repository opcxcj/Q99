using System.Windows;
using System.Windows.Media;
using Q99.Models;

namespace Q99.UI.Themes;

public static class ThemeManager
{
    public static void ApplyTheme(
        bool dark,
        AppColorTheme lightTheme = AppColorTheme.OceanBlue,
        DarkAppColorTheme darkTheme = DarkAppColorTheme.PureWhite)
    {
        var res = Application.Current.Resources;

        Set(res, "BgBrush", dark ? "#0B1120" : "#F3F6FB");
        Set(res, "SurfaceBrush", dark ? "#131C31" : "#FFFFFF");
        Set(res, "SurfaceAltBrush", dark ? "#1A2540" : "#F8FAFC");
        Set(res, "BorderBrush", dark ? "#273552" : "#E2E8F0");
        Set(res, "TextPrimaryBrush", dark ? "#F8FAFC" : "#0F172A");
        Set(res, "TextSecondaryBrush", dark ? "#94A3B8" : "#64748B");

        if (!dark)
        {
            var (accent, hover, soft, connected) = lightTheme switch
            {
                AppColorTheme.Emerald => ("#059669", "#047857", "#ECFDF5", "#10B981"),
                AppColorTheme.Violet  => ("#7C3AED", "#6D28D9", "#F5F3FF", "#8B5CF6"),
                AppColorTheme.Amber   => ("#D97706", "#B45309", "#FFFBEB", "#F59E0B"),
                AppColorTheme.Crimson => ("#E11D48", "#BE123C", "#FFF1F2", "#F43F5E"),
                _                     => ("#2563EB", "#1D4ED8", "#EFF6FF", "#38BDF8")
            };

            Set(res, "AccentBrush", accent);
            Set(res, "AccentHoverBrush", hover);
            Set(res, "AccentSoftBrush", soft);

            Set(res, "ConnectedProgressBrush", connected);
            Set(res, "ConnectedButtonBgBrush", connected);
            Set(res, "ConnectedButtonFgBrush", "#FFFFFF");
            Set(res, "ConnectedButtonSubFgBrush", "#F8FAFC");
        }
        else
        {
            var (accent, hover, soft, connected, btnFg, btnSubFg) = darkTheme switch
            {
                DarkAppColorTheme.ElectricCyan => ("#38BDF8", "#0EA5E9", "#172E4D", "#38BDF8", "#0B1120", "#0F172A"),
                DarkAppColorTheme.NeonMint     => ("#34D399", "#10B981", "#0D2E29", "#34D399", "#052E16", "#064E3B"),
                DarkAppColorTheme.SoftViolet   => ("#A78BFA", "#8B5CF6", "#231942", "#A78BFA", "#1E103C", "#2E1065"),
                DarkAppColorTheme.WarmGold     => ("#FBBF24", "#F59E0B", "#2D210B", "#FBBF24", "#291603", "#451A03"),
                DarkAppColorTheme.CoralRose    => ("#FB7185", "#F43F5E", "#34131E", "#FB7185", "#2D0712", "#4C0519"),
                _                              => ("#38BDF8", "#0EA5E9", "#172E4D", "#FFFFFF", "#0B1120", "#334155")
            };

            Set(res, "AccentBrush", accent);
            Set(res, "AccentHoverBrush", hover);
            Set(res, "AccentSoftBrush", soft);

            Set(res, "ConnectedProgressBrush", connected);
            Set(res, "ConnectedButtonBgBrush", connected);
            Set(res, "ConnectedButtonFgBrush", btnFg);
            Set(res, "ConnectedButtonSubFgBrush", btnSubFg);
        }

        Set(res, "ReconnectingBrush", dark ? "#C084FC" : "#9333EA");
        Set(res, "ReconnectingSoftBrush", dark ? "#2E1065" : "#F3E8FF");

        Set(res, "SuccessBrush", dark ? "#34D399" : "#059669");
        Set(res, "SuccessSoftBrush", dark ? "#0D2E29" : "#ECFDF5");

        Set(res, "WarningBrush", dark ? "#FBBF24" : "#D97706");
        Set(res, "WarningSoftBrush", dark ? "#2D210B" : "#FFFBEB");

        Set(res, "DangerBrush", dark ? "#F87171" : "#DC2626");
        Set(res, "DangerSoftBrush", dark ? "#32151C" : "#FEF2F2");

        Set(res, "TrackBrush", dark ? "#1E293B" : "#E2E8F0");
    }

    private static void Set(ResourceDictionary res, string key, string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        res[key] = brush;
    }
}
