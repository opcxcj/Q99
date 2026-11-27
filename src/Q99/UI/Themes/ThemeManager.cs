using System.Windows;
using System.Windows.Media;
using Q99.Models;

namespace Q99.UI.Themes;

public static class ThemeManager
{
    public static void ApplyTheme(bool dark, AppColorTheme colorTheme = AppColorTheme.OceanBlue)
    {
        var res = Application.Current.Resources;

        Set(res, "BgBrush", dark ? "#0B1120" : "#F3F6FB");
        Set(res, "SurfaceBrush", dark ? "#131C31" : "#FFFFFF");
        Set(res, "SurfaceAltBrush", dark ? "#1A2540" : "#F8FAFC");
        Set(res, "BorderBrush", dark ? "#273552" : "#E2E8F0");
        Set(res, "TextPrimaryBrush", dark ? "#F8FAFC" : "#0F172A");
        Set(res, "TextSecondaryBrush", dark ? "#94A3B8" : "#64748B");

        var (accentLight, accentDark, hoverLight, hoverDark, softLight, softDark, lightConnected) = colorTheme switch
        {
            AppColorTheme.Emerald => ("#059669", "#34D399", "#047857", "#10B981", "#ECFDF5", "#0D2E29", "#10B981"),
            AppColorTheme.Violet  => ("#7C3AED", "#A78BFA", "#6D28D9", "#8B5CF6", "#F5F3FF", "#231942", "#8B5CF6"),
            AppColorTheme.Amber   => ("#D97706", "#FBBF24", "#B45309", "#F59E0B", "#FFFBEB", "#2D210B", "#F59E0B"),
            AppColorTheme.Crimson => ("#E11D48", "#FB7185", "#BE123C", "#F43F5E", "#FFF1F2", "#34131E", "#F43F5E"),
            _                     => ("#2563EB", "#38BDF8", "#1D4ED8", "#0EA5E9", "#EFF6FF", "#172E4D", "#38BDF8")
        };

        Set(res, "AccentBrush", dark ? accentDark : accentLight);
        Set(res, "AccentHoverBrush", dark ? hoverDark : hoverLight);
        Set(res, "AccentSoftBrush", dark ? softDark : softLight);

        // حالت Connected:
        // در لایت مود هم‌رنگ تم انتخابی (پیش‌فرض آبی #38BDF8) | در دارک مود سفید (#FFFFFF)
        Set(res, "ConnectedProgressBrush", dark ? "#FFFFFF" : lightConnected);
        Set(res, "ConnectedButtonBgBrush", dark ? "#FFFFFF" : lightConnected);
        Set(res, "ConnectedButtonFgBrush", dark ? "#0B1120" : "#FFFFFF");
        Set(res, "ConnectedButtonSubFgBrush", dark ? "#334155" : "#F8FAFC");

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
