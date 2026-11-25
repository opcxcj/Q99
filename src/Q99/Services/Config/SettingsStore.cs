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
            return JsonSerializer.Deserialize<Q99Settings>(json) ?? new Q99Settings();
        }
        catch
        {
            return new Q99Settings();
        }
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
