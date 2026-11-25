using System.Windows;
using System.Windows.Media;

namespace Q99.UI.Themes;

public static class ThemeManager
{
    public static void ApplyTheme(bool dark)
    {
        var res = Application.Current.Resources;

        Set(res, "BgBrush", dark ? "#0B1120" : "#F3F6FB");
        Set(res, "SurfaceBrush", dark ? "#131C31" : "#FFFFFF");
        Set(res, "SurfaceAltBrush", dark ? "#1A2540" : "#F8FAFC");
        Set(res, "BorderBrush", dark ? "#273552" : "#E2E8F0");
        Set(res, "TextPrimaryBrush", dark ? "#F8FAFC" : "#0F172A");
        Set(res, "TextSecondaryBrush", dark ? "#94A3B8" : "#64748B");

        Set(res, "AccentBrush", dark ? "#38BDF8" : "#2563EB");
        Set(res, "AccentHoverBrush", dark ? "#0EA5E9" : "#1D4ED8");
        Set(res, "AccentSoftBrush", dark ? "#172E4D" : "#EFF6FF");

        // حالت Connected:
        // لایت‌مود = دکمه و پراگرس آبی (#38BDF8) با متن سفید
        // دارک‌مود = دکمه و پراگرس سفید (#FFFFFF) با متن تیره
        Set(res, "ConnectedProgressBrush", dark ? "#FFFFFF" : "#38BDF8");
        Set(res, "ConnectedButtonBgBrush", dark ? "#FFFFFF" : "#38BDF8");
        Set(res, "ConnectedButtonFgBrush", dark ? "#0B1120" : "#FFFFFF");
        Set(res, "ConnectedButtonSubFgBrush", dark ? "#334155" : "#E0F2FE");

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
