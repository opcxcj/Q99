using System.IO;
using System.Text.Json;
using Q99.Models;

namespace Q99.Services.Config;

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private static readonly object SaveLock = new();

    public static Q99Settings Load()
    {
        try
        {
            if (!File.Exists(AppPaths.SettingsFile))
                return new Q99Settings();

            string json = File.ReadAllText(AppPaths.SettingsFile);
            var cfg = JsonSerializer.Deserialize<Q99Settings>(json) ?? new Q99Settings();
            SanitizeEnums(cfg);
            return cfg;
        }
        catch
        {
            return new Q99Settings();
        }
    }

    private static void SanitizeEnums(Q99Settings cfg)
    {
        if (!Enum.IsDefined(cfg.Mode)) cfg.Mode = CoreMode.AetherOnly;
        if (!Enum.IsDefined(cfg.AetherProto)) cfg.AetherProto = AetherProtocol.MasqueH3;
        if (!Enum.IsDefined(cfg.IpMode)) cfg.IpMode = IpScanMode.IPv4;
        if (!Enum.IsDefined(cfg.TorBridgeMode)) cfg.TorBridgeMode = TorBridgeType.Direct;
        if (!Enum.IsDefined(cfg.PsiphonTransportMode)) cfg.PsiphonTransportMode = PsiphonMode.Auto;
        if (!Enum.IsDefined(cfg.ColorTheme)) cfg.ColorTheme = AppColorTheme.OceanBlue;
        if (!Enum.IsDefined(cfg.DarkColorTheme)) cfg.DarkColorTheme = DarkAppColorTheme.PureWhite;
    }

    public static void Save(Q99Settings settings)
    {
        lock (SaveLock)
        {
            string tempPath = AppPaths.SettingsFile + ".tmp";
            string json = JsonSerializer.Serialize(settings, JsonOpts);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, AppPaths.SettingsFile, overwrite: true);
        }
    }
}
