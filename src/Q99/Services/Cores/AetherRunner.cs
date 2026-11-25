using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Security;

namespace Q99.Services.Cores;

public static class AetherRunner
{
    public static void Start(
        ProcessSupervisor supervisor,
        Q99Settings cfg,
        int? upstreamPort,
        Action<string> log)
    {
        string exePath = Path.Combine(AppPaths.CoresDir, "aether.exe");
        string configFile = Path.Combine(AppPaths.RuntimeDir, "aether.toml");

        var args = new List<string>
        {
            "--config", configFile,
            "--bind", $"127.0.0.1:{cfg.AetherSocksPort}",
            "--scan", cfg.ScanMode
        };

        if (cfg.ForceIPv4Endpoints) args.Add("-4");
        if (cfg.EnableFirewallNoize) { args.Add("--noize"); args.Add("firewall"); }

        switch (cfg.AetherProto)
        {
            case AetherProtocol.MasqueH3: args.Add("--masque"); break;
            case AetherProtocol.MasqueH2: args.Add("--masque"); args.Add("--h2"); break;
            case AetherProtocol.WireGuard: args.Add("--wg"); break;
            case AetherProtocol.Gool: args.Add("--gool"); break;
            case AetherProtocol.GoolClassic: args.Add("--gool-classic"); break;
            case AetherProtocol.NestedMasque: args.Add("--mim"); break;
        }

        if (cfg.Mode == CoreMode.TorViaAether)
        {
            args.Add(cfg.TorStyle switch
            {
                TorRoutingStyle.WarpThenTor => "--tor",
                TorRoutingStyle.TorThenWarp => "--tor-reverse",
                _ => "--tor-only"
            });
        }

        if (upstreamPort.HasValue && !string.IsNullOrWhiteSpace(cfg.AetherUpstreamFlag))
        {
            args.Add(cfg.AetherUpstreamFlag.Trim());
            args.Add($"socks5://127.0.0.1:{upstreamPort.Value}");
        }

        log("Starting Aether core...");
        supervisor.StartManaged(exePath, args, AppPaths.CoresDir, m => log($"[aether] {m}"));
    }
}
