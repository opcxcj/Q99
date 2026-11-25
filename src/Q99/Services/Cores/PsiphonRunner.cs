using System.Text.Json;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Security;

namespace Q99.Services.Cores;

public static class PsiphonRunner
{
    public static void Start(
        ProcessSupervisor supervisor,
        Q99Settings cfg,
        Action<string> log)
    {
        string exePath = Path.Combine(AppPaths.CoresDir, "psiphon-tunnel-core.exe");
        string dataDir = Path.Combine(AppPaths.RuntimeDir, "psiphon-data");
        Directory.CreateDirectory(dataDir);

        string userConfig = Path.Combine(AppPaths.CoresDir, "psiphon.config");
        string configToUse = userConfig;

        if (!File.Exists(userConfig))
        {
            configToUse = Path.Combine(AppPaths.RuntimeDir, "psiphon.generated.json");
            var minimal = new
            {
                DataRootDirectory = dataDir,
                ListenInterface = "127.0.0.1",
                LocalSocksProxyPort = cfg.PsiphonSocksPort,
                EgressRegion = cfg.PsiphonRegion.Trim().ToUpperInvariant()
            };
            File.WriteAllText(configToUse, JsonSerializer.Serialize(minimal));
        }

        log("Starting Psiphon core...");
        supervisor.StartManaged(exePath, new[] { "-config", configToUse }, AppPaths.CoresDir, m => log($"[psiphon] {m}"));
    }
}
