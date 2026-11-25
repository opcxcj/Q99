using System.Windows;
using System.Windows.Media;

namespace Q99.UI.Themes;

public static class ThemeManager
{
    public static void ApplyTheme(bool dark)
    {
        var res = Application.Current.Resources;

        Set(res, "BgBrush", dark ? "#0F172A" : "#F8FAFC");
        Set(res, "SurfaceBrush", dark ? "#1E293B" : "#FFFFFF");
        Set(res, "BorderBrush", dark ? "#334155" : "#E2E8F0");
        Set(res, "TextPrimaryBrush", dark ? "#F8FAFC" : "#0F172A");
        Set(res, "TextSecondaryBrush", dark ? "#94A3B8" : "#64748B");

        Set(res, "CircleOffFillBrush", dark ? "#1E293B" : "#E4EBF1");
        Set(res, "CircleOffBorderBrush", dark ? "#334155" : "#CBD5E1");
        Set(res, "CircleConnectingFillBrush", dark ? "#451A03" : "#FEF3C7");
        Set(res, "CircleConnectingBorderBrush", dark ? "#D97706" : "#F59E0B");
        Set(res, "CircleOnFillBrush", dark ? "#1E3A8A" : "#DBEAFE");
        Set(res, "CircleOnBorderBrush", dark ? "#3B82F6" : "#2563EB");

        Set(res, "AccentBrush", dark ? "#3B82F6" : "#2563EB");
    }

    private static void Set(ResourceDictionary res, string key, string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        res[key] = brush;
    }
}
