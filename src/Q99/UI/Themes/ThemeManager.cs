using System.Windows;
using System.Windows.Media;
using Q99.Models;

namespace Q99.UI.Themes;

public sealed record Q99Palette(
    AppThemePreset Preset,
    bool IsDark,
    string BgTop,
    string BgMid,
    string BgBottom,
    ThemeTexture Texture,
    string TextureHighlight,
    string TextureShadow,
    string Surface,
    string SurfaceAlt,
    string MenuSurface,
    string Border,
    string TextPrimary,
    string TextSecondary,
    string Accent,
    string AccentHover,
    string AccentSoft,
    string ConnectedProgress,
    string ConnectedButtonBg,
    string ConnectedButtonFg,
    string ConnectedButtonSubFg,
    string Reconnecting,
    string ReconnectingSoft,
    string Success,
    string SuccessSoft,
    string Warning,
    string WarningSoft,
    string Danger,
    string DangerSoft,
    string Track);

public static class ThemeManager
{
    public static Q99Palette GetPalette(AppThemePreset preset) => preset switch
    {
        AppThemePreset.ClassicLight => new(
            Preset: preset,
            IsDark: false,
            BgTop: "#FFF3F6FB",
            BgMid: "#FFF3F6FB",
            BgBottom: "#FFE9EFF8",
            Texture: ThemeTexture.None,
            TextureHighlight: "#00000000",
            TextureShadow: "#00000000",
            Surface: "#FFFFFFFF",
            SurfaceAlt: "#FFF8FAFC",
            MenuSurface: "#FFFFFFFF",
            Border: "#FFE2E8F0",
            TextPrimary: "#FF0F172A",
            TextSecondary: "#FF64748B",
            Accent: "#FF2563EB",
            AccentHover: "#FF1D4ED8",
            AccentSoft: "#FFEFF6FF",
            ConnectedProgress: "#FF38BDF8",
            ConnectedButtonBg: "#FF38BDF8",
            ConnectedButtonFg: "#FFFFFFFF",
            ConnectedButtonSubFg: "#FFF8FAFC",
            Reconnecting: "#FF9333EA",
            ReconnectingSoft: "#FFF3E8FF",
            Success: "#FF059669",
            SuccessSoft: "#FFECFDF5",
            Warning: "#FFD97706",
            WarningSoft: "#FFFFFBEB",
            Danger: "#FFDC2626",
            DangerSoft: "#FFFEF2F2",
            Track: "#FFE2E8F0"),

        AppThemePreset.ClassicDark => new(
            Preset: preset,
            IsDark: true,
            BgTop: "#FF0B1120",
            BgMid: "#FF0B1120",
            BgBottom: "#FF10192E",
            Texture: ThemeTexture.None,
            TextureHighlight: "#00000000",
            TextureShadow: "#00000000",
            Surface: "#FF131C31",
            SurfaceAlt: "#FF1A2540",
            MenuSurface: "#FF131C31",
            Border: "#FF273552",
            TextPrimary: "#FFF8FAFC",
            TextSecondary: "#FF94A3B8",
            Accent: "#FF38BDF8",
            AccentHover: "#FF0EA5E9",
            AccentSoft: "#FF172E4D",
            ConnectedProgress: "#FF38BDF8",
            ConnectedButtonBg: "#FF38BDF8",
            ConnectedButtonFg: "#FF0B1120",
            ConnectedButtonSubFg: "#FF0F172A",
            Reconnecting: "#FFC084FC",
            ReconnectingSoft: "#FF2E1065",
            Success: "#FF34D399",
            SuccessSoft: "#FF0D2E29",
            Warning: "#FFFBBF24",
            WarningSoft: "#FF2D210B",
            Danger: "#FFF87171",
            DangerSoft: "#FF32151C",
            Track: "#FF1E293B"),

        AppThemePreset.AuroraField => new(
            Preset: preset,
            IsDark: true,
            BgTop: "#FF1A2B45",
            BgMid: "#FF1D4334",
            BgBottom: "#FF060E08",
            Texture: ThemeTexture.LedMatrix,
            TextureHighlight: "#228BC79F",
            TextureShadow: "#28000000",
            Surface: "#CC0D1B14",
            SurfaceAlt: "#CC152A20",
            MenuSurface: "#FA102119",
            Border: "#558BC79F",
            TextPrimary: "#FFF2FBF5",
            TextSecondary: "#FF9EC7B0",
            Accent: "#FF5EEAD4",
            AccentHover: "#FF2DD4BF",
            AccentSoft: "#335EEAD4",
            ConnectedProgress: "#FF8BC79F",
            ConnectedButtonBg: "#FF6EE7B7",
            ConnectedButtonFg: "#FF05180F",
            ConnectedButtonSubFg: "#FF0B2B1C",
            Reconnecting: "#FF93C5FD",
            ReconnectingSoft: "#331E3A8A",
            Success: "#FF4ADE80",
            SuccessSoft: "#3314532D",
            Warning: "#FFFCD34D",
            WarningSoft: "#33451A03",
            Danger: "#FFF87171",
            DangerSoft: "#38450A0A",
            Track: "#448BC79F"),

        AppThemePreset.KelpForest => new(
            Preset: preset,
            IsDark: true,
            BgTop: "#FF0D1D17",
            BgMid: "#FF183A31",
            BgBottom: "#FF38452C",
            Texture: ThemeTexture.FlutedGlass,
            TextureHighlight: "#1EE3D7A4",
            TextureShadow: "#36040A07",
            Surface: "#CF0F211B",
            SurfaceAlt: "#CF183128",
            MenuSurface: "#FA122720",
            Border: "#4DA5A36E",
            TextPrimary: "#FFF6F5EB",
            TextSecondary: "#FFB8C4AF",
            Accent: "#FFD9C97E",
            AccentHover: "#FFE3D7A4",
            AccentSoft: "#30D9C97E",
            ConnectedProgress: "#FFE3D7A4",
            ConnectedButtonBg: "#FFE3D7A4",
            ConnectedButtonFg: "#FF0D1D17",
            ConnectedButtonSubFg: "#FF1B332A",
            Reconnecting: "#FFA7F3D0",
            ReconnectingSoft: "#33064E3B",
            Success: "#FF6EE7B7",
            SuccessSoft: "#33064E3B",
            Warning: "#FFFBBF24",
            WarningSoft: "#33451A03",
            Danger: "#FFFCA5A5",
            DangerSoft: "#38450A0A",
            Track: "#44A5A36E"),

        AppThemePreset.SageHorizon => new(
            Preset: preset,
            IsDark: true,
            BgTop: "#FF0E1A31",
            BgMid: "#FF233E61",
            BgBottom: "#FF25453C",
            Texture: ThemeTexture.HexDots,
            TextureHighlight: "#209DB6D8",
            TextureShadow: "#28050A14",
            Surface: "#CF112039",
            SurfaceAlt: "#CF1A2F4F",
            MenuSurface: "#FA13233E",
            Border: "#527C9FC4",
            TextPrimary: "#FFF3F7FC",
            TextSecondary: "#FFA8C0DA",
            Accent: "#FF7CC4FA",
            AccentHover: "#FF38BDF8",
            AccentSoft: "#337CC4FA",
            ConnectedProgress: "#FF93C5FD",
            ConnectedButtonBg: "#FF93C5FD",
            ConnectedButtonFg: "#FF0C182E",
            ConnectedButtonSubFg: "#FF172D52",
            Reconnecting: "#FFC4B5FD",
            ReconnectingSoft: "#333B0764",
            Success: "#FF6EE7B7",
            SuccessSoft: "#33064E3B",
            Warning: "#FFFCD34D",
            WarningSoft: "#33451A03",
            Danger: "#FFF87171",
            DangerSoft: "#38450A0A",
            Track: "#447C9FC4"),

        AppThemePreset.MossLight => new(
            Preset: preset,
            IsDark: false,
            BgTop: "#FFE7EBE0",
            BgMid: "#FFC7D3BC",
            BgBottom: "#FFA2B696",
            Texture: ThemeTexture.Engraving,
            TextureHighlight: "#30FFFFFF",
            TextureShadow: "#1E1A2A1C",
            Surface: "#DCF7F9F4",
            SurfaceAlt: "#DCEEF2E8",
            MenuSurface: "#FAF7F9F4",
            Border: "#998EA384",
            TextPrimary: "#FF132016",
            TextSecondary: "#FF475C4A",
            Accent: "#FF3D6B42",
            AccentHover: "#FF2D5331",
            AccentSoft: "#283D6B42",
            ConnectedProgress: "#FF3D6B42",
            ConnectedButtonBg: "#FF2D5331",
            ConnectedButtonFg: "#FFF7F9F4",
            ConnectedButtonSubFg: "#FFDCE7D6",
            Reconnecting: "#FF7C3AED",
            ReconnectingSoft: "#267C3AED",
            Success: "#FF15803D",
            SuccessSoft: "#2415803D",
            Warning: "#FFB45309",
            WarningSoft: "#24B45309",
            Danger: "#FFB91C1C",
            DangerSoft: "#22B91C1C",
            Track: "#665D795D"),

        AppThemePreset.YuzuGrove => new(
            Preset: preset,
            IsDark: false,
            BgTop: "#FFF6F2D9",
            BgMid: "#FFE8DFAA",
            BgBottom: "#FFCDC882",
            Texture: ThemeTexture.TriangleDots,
            TextureHighlight: "#38FFFFFF",
            TextureShadow: "#1E4B5220",
            Surface: "#E0FCFBF2",
            SurfaceAlt: "#E0F4F1DF",
            MenuSurface: "#FAFCFBF2",
            Border: "#99B6AE6B",
            TextPrimary: "#FF212610",
            TextSecondary: "#FF5B6236",
            Accent: "#FF6B7F23",
            AccentHover: "#FF556718",
            AccentSoft: "#286B7F23",
            ConnectedProgress: "#FF6B7F23",
            ConnectedButtonBg: "#FF596B1B",
            ConnectedButtonFg: "#FFFCFBF2",
            ConnectedButtonSubFg: "#FFE9EBC8",
            Reconnecting: "#FF7C3AED",
            ReconnectingSoft: "#247C3AED",
            Success: "#FF15803D",
            SuccessSoft: "#2215803D",
            Warning: "#FFB45309",
            WarningSoft: "#24B45309",
            Danger: "#FFB91C1C",
            DangerSoft: "#22B91C1C",
            Track: "#668D9348"),

        AppThemePreset.MidnightOcean => new(
            Preset: preset,
            IsDark: true,
            BgTop: "#FF060E1C",
            BgMid: "#FF0D2444",
            BgBottom: "#FF10385C",
            Texture: ThemeTexture.Engraving,
            TextureHighlight: "#1C38BDF8",
            TextureShadow: "#2802060D",
            Surface: "#D20B172B",
            SurfaceAlt: "#D2132440",
            MenuSurface: "#FA0E1D34",
            Border: "#4D38BDF8",
            TextPrimary: "#FFF0F9FF",
            TextSecondary: "#FF93C5FD",
            Accent: "#FF38BDF8",
            AccentHover: "#FF0EA5E9",
            AccentSoft: "#2E38BDF8",
            ConnectedProgress: "#FF38BDF8",
            ConnectedButtonBg: "#FF38BDF8",
            ConnectedButtonFg: "#FF061121",
            ConnectedButtonSubFg: "#FF0C2342",
            Reconnecting: "#FFC084FC",
            ReconnectingSoft: "#334C1D95",
            Success: "#FF34D399",
            SuccessSoft: "#33064E3B",
            Warning: "#FFFBBF24",
            WarningSoft: "#33451A03",
            Danger: "#FFF87171",
            DangerSoft: "#38450A0A",
            Track: "#4438BDF8"),

        AppThemePreset.CrimsonDusk => new(
            Preset: preset,
            IsDark: true,
            BgTop: "#FF170811",
            BgMid: "#FF3C1028",
            BgBottom: "#FF4F172F",
            Texture: ThemeTexture.FlutedGlass,
            TextureHighlight: "#1CFB7185",
            TextureShadow: "#380A0307",
            Surface: "#D21F0B17",
            SurfaceAlt: "#D22E1223",
            MenuSurface: "#FA240E1B",
            Border: "#4DFB7185",
            TextPrimary: "#FFFFF1F5",
            TextSecondary: "#FFFDA4AF",
            Accent: "#FFFB7185",
            AccentHover: "#FFF43F5E",
            AccentSoft: "#30FB7185",
            ConnectedProgress: "#FFFB7185",
            ConnectedButtonBg: "#FFFB7185",
            ConnectedButtonFg: "#FF280612",
            ConnectedButtonSubFg: "#FF450B20",
            Reconnecting: "#FFD8B4FE",
            ReconnectingSoft: "#334C1D95",
            Success: "#FF34D399",
            SuccessSoft: "#33064E3B",
            Warning: "#FFFBBF24",
            WarningSoft: "#33451A03",
            Danger: "#FFFCA5A5",
            DangerSoft: "#38450A0A",
            Track: "#44FB7185"),

        _ => GetPalette(AppThemePreset.ClassicLight)
    };

    public static void ApplyTheme(AppThemePreset preset)
    {
        var p = GetPalette(preset);
        var res = Application.Current.Resources;

        res["BgGradientBrush"] = BuildGradientBrush(p);
        res["BgTextureBrush"] = BuildTextureBrush(p);
        SetBrush(res, "BgBrush", p.BgTop);

        SetBrush(res, "SurfaceBrush", p.Surface);
        SetBrush(res, "SurfaceAltBrush", p.SurfaceAlt);
        SetBrush(res, "MenuSurfaceBrush", p.MenuSurface);
        SetBrush(res, "BorderBrush", p.Border);
        SetBrush(res, "TextPrimaryBrush", p.TextPrimary);
        SetBrush(res, "TextSecondaryBrush", p.TextSecondary);

        SetBrush(res, "AccentBrush", p.Accent);
        SetBrush(res, "AccentHoverBrush", p.AccentHover);
        SetBrush(res, "AccentSoftBrush", p.AccentSoft);
        SetBrush(res, "PrimaryButtonFgBrush", p.IsDark ? p.ConnectedButtonFg : "#FFFFFFFF");

        SetBrush(res, "ConnectedProgressBrush", p.ConnectedProgress);
        SetBrush(res, "ConnectedButtonBgBrush", p.ConnectedButtonBg);
        SetBrush(res, "ConnectedButtonFgBrush", p.ConnectedButtonFg);
        SetBrush(res, "ConnectedButtonSubFgBrush", p.ConnectedButtonSubFg);

        SetBrush(res, "ReconnectingBrush", p.Reconnecting);
        SetBrush(res, "ReconnectingSoftBrush", p.ReconnectingSoft);

        SetBrush(res, "SuccessBrush", p.Success);
        SetBrush(res, "SuccessSoftBrush", p.SuccessSoft);

        SetBrush(res, "WarningBrush", p.Warning);
        SetBrush(res, "WarningSoftBrush", p.WarningSoft);

        SetBrush(res, "DangerBrush", p.Danger);
        SetBrush(res, "DangerSoftBrush", p.DangerSoft);

        SetBrush(res, "TrackBrush", p.Track);
    }

    public static Brush BuildGradientBrush(Q99Palette p)
    {
        var brush = new LinearGradientBrush(
            new GradientStopCollection
            {
                new GradientStop(ParseColor(p.BgTop), 0.0),
                new GradientStop(ParseColor(p.BgMid), 0.5),
                new GradientStop(ParseColor(p.BgBottom), 1.0)
            },
            new Point(0, 0),
            new Point(0, 1));
        brush.Freeze();
        return brush;
    }

    public static Brush BuildTextureBrush(Q99Palette p)
    {
        if (p.Texture == ThemeTexture.None)
            return Brushes.Transparent;

        var hiBrush = new SolidColorBrush(ParseColor(p.TextureHighlight));
        hiBrush.Freeze();
        var shBrush = new SolidColorBrush(ParseColor(p.TextureShadow));
        shBrush.Freeze();

        var group = new DrawingGroup();
        double tileW;
        double tileH;

        switch (p.Texture)
        {
            case ThemeTexture.LedMatrix:
            {
                const double s = 12.0;
                tileW = s;
                tileH = s;
                group.Children.Add(TransparentBounds(tileW, tileH));
                group.Children.Add(new GeometryDrawing(shBrush, null,
                    new EllipseGeometry(new Point(s * 0.52, s * 0.52), s * 0.28, s * 0.28)));
                group.Children.Add(new GeometryDrawing(hiBrush, null,
                    new EllipseGeometry(new Point(s * 0.48, s * 0.48), s * 0.27, s * 0.27)));
                break;
            }

            case ThemeTexture.HexDots:
            {
                const double w = 14.0;
                const double h = 24.0;
                const double r = w * 0.20;
                tileW = w;
                tileH = h;
                group.Children.Add(TransparentBounds(tileW, tileH));
                group.Children.Add(new GeometryDrawing(shBrush, null,
                    new EllipseGeometry(new Point(w * 0.26, h * 0.26), r, r)));
                group.Children.Add(new GeometryDrawing(shBrush, null,
                    new EllipseGeometry(new Point(w * 0.76, h * 0.76), r, r)));
                group.Children.Add(new GeometryDrawing(hiBrush, null,
                    new EllipseGeometry(new Point(w * 0.24, h * 0.24), r, r)));
                group.Children.Add(new GeometryDrawing(hiBrush, null,
                    new EllipseGeometry(new Point(w * 0.74, h * 0.74), r, r)));
                break;
            }

            case ThemeTexture.TriangleDots:
            {
                const double s = 18.0;
                const double r = s * 0.20;
                tileW = s;
                tileH = s;
                group.Children.Add(TransparentBounds(tileW, tileH));
                group.Children.Add(new GeometryDrawing(shBrush, null, MakeTriangle(s * 0.26, s * 0.28, r)));
                group.Children.Add(new GeometryDrawing(hiBrush, null, MakeTriangle(s * 0.25, s * 0.26, r)));
                group.Children.Add(new GeometryDrawing(shBrush, null, MakeTriangle(s * 0.76, s * 0.78, r)));
                group.Children.Add(new GeometryDrawing(hiBrush, null, MakeTriangle(s * 0.75, s * 0.76, r)));
                break;
            }

            case ThemeTexture.FlutedGlass:
            {
                const double w = 14.0;
                const double h = 4.0;
                tileW = w;
                tileH = h;
                var fluteBrush = new LinearGradientBrush(
                    new GradientStopCollection
                    {
                        new GradientStop(ParseColor(p.TextureHighlight), 0.0),
                        new GradientStop(Colors.Transparent, 0.45),
                        new GradientStop(ParseColor(p.TextureShadow), 1.0)
                    },
                    new Point(0, 0),
                    new Point(1, 0));
                fluteBrush.Freeze();
                group.Children.Add(new GeometryDrawing(fluteBrush, null, new RectangleGeometry(new Rect(0, 0, w, h))));
                break;
            }

            case ThemeTexture.Engraving:
            {
                const double s = 10.0;
                tileW = s;
                tileH = s;
                group.ClipGeometry = new RectangleGeometry(new Rect(0, 0, s, s));
                group.Children.Add(TransparentBounds(tileW, tileH));

                var shPen = new Pen(shBrush, 1.1);
                shPen.Freeze();
                var hiPen = new Pen(hiBrush, 1.1);
                hiPen.Freeze();

                group.Children.Add(new GeometryDrawing(null, shPen, new LineGeometry(new Point(-s, s), new Point(s, -s))));
                group.Children.Add(new GeometryDrawing(null, shPen, new LineGeometry(new Point(0, s), new Point(s, 0))));
                group.Children.Add(new GeometryDrawing(null, shPen, new LineGeometry(new Point(0, 2 * s), new Point(2 * s, 0))));

                const double shift = 1.0;
                group.Children.Add(new GeometryDrawing(null, hiPen, new LineGeometry(new Point(-s + shift, s + shift), new Point(s + shift, -s + shift))));
                group.Children.Add(new GeometryDrawing(null, hiPen, new LineGeometry(new Point(shift, s + shift), new Point(s + shift, shift))));
                group.Children.Add(new GeometryDrawing(null, hiPen, new LineGeometry(new Point(shift, 2 * s + shift), new Point(2 * s + shift, shift))));
                break;
            }

            default:
                return Brushes.Transparent;
        }

        group.Freeze();
        var tile = new DrawingBrush(group)
        {
            TileMode = TileMode.Tile,
            Stretch = Stretch.None,
            Viewport = new Rect(0, 0, tileW, tileH),
            ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, tileW, tileH),
            ViewboxUnits = BrushMappingMode.Absolute
        };
        tile.Freeze();
        return tile;
    }

    private static GeometryDrawing TransparentBounds(double w, double h) =>
        new(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, w, h)));

    private static PathGeometry MakeTriangle(double cx, double cy, double r)
    {
        var fig = new PathFigure { StartPoint = new Point(cx, cy - r), IsClosed = true };
        fig.Segments.Add(new LineSegment(new Point(cx + r * 0.88, cy + r * 0.65), true));
        fig.Segments.Add(new LineSegment(new Point(cx - r * 0.88, cy + r * 0.65), true));
        var geo = new PathGeometry();
        geo.Figures.Add(fig);
        geo.Freeze();
        return geo;
    }

    public static Color ParseColor(string hex) =>
        (Color)ColorConverter.ConvertFromString(hex)!;

    public static SolidColorBrush CreateFrozenBrush(string hex)
    {
        var brush = new SolidColorBrush(ParseColor(hex));
        brush.Freeze();
        return brush;
    }

    private static void SetBrush(ResourceDictionary res, string key, string hex) =>
        res[key] = CreateFrozenBrush(hex);
}
