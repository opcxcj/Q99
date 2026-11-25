using System.IO;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Security;

namespace Q99.Services.Cores;

public static class AetherRunner
{
    public static int Start(
        ProcessSupervisor supervisor,
        Q99Settings cfg,
        Action<string> log)
    {
        string exePath = Path.Combine(AppPaths.CoresDir, "aether.exe");
        string configFile = Path.Combine(AppPaths.RuntimeDir, "aether.toml");

        var args = new List<string>
        {
            "--config", configFile,
            "--scan", cfg.ScanMode
        };

        if (cfg.ForceIPv4Endpoints) args.Add("-4");
        if (cfg.EnableFirewallNoize) args.Add("--fragment"); // فلگ استاندارد v2.4.0

        // در حالت‌های غیر از PsiphonOnly / TorOnly، پروتکل اصلی Aether را ست می‌کنیم
        if (cfg.Mode != CoreMode.PsiphonOnly &&
            !(cfg.Mode == CoreMode.TorViaAether && cfg.TorStyle == TorRoutingStyle.TorOnly))
        {
            switch (cfg.AetherProto)
            {
                case AetherProtocol.MasqueH3: args.Add("--masque"); break;
                case AetherProtocol.MasqueH2: args.Add("--masque"); args.Add("--h2"); break;
                case AetherProtocol.WireGuard: args.Add("--wg"); break;
                case AetherProtocol.Gool: args.Add("--gool"); break;
                case AetherProtocol.GoolClassic: args.Add("--gool-classic"); break;
                case AetherProtocol.NestedMasque: args.Add("--mim"); break;
            }
        }

        int finalSocksPort;
        switch (cfg.Mode)
        {
            case CoreMode.AetherOnly:
                args.Add("--bind");
                args.Add($"127.0.0.1:{cfg.AetherSocksPort}");
                finalSocksPort = cfg.AetherSocksPort;
                break;

            case CoreMode.PsiphonOnly:
                args.Add("--psiphon-only");
                args.Add("--psiphon-bind");
                args.Add($"127.0.0.1:{cfg.PsiphonSocksPort}");
                finalSocksPort = cfg.PsiphonSocksPort;
                break;

            case CoreMode.ChainedPsiphonFirst:
                // Psiphon تونل اول، سپس WARP از دل آن رد می‌شود
                args.Add("--psiphon-reverse");
                args.Add("--psiphon-bind");
                args.Add($"127.0.0.1:{cfg.PsiphonSocksPort}");
                args.Add("--bind");
                args.Add($"127.0.0.1:{cfg.AetherSocksPort}");
                finalSocksPort = cfg.AetherSocksPort;
                break;

            case CoreMode.TorViaAether:
                args.Add("--tor-bind");
                args.Add($"127.0.0.1:{cfg.AetherTorSocksPort}");
                if (cfg.TorStyle == TorRoutingStyle.TorOnly)
                {
                    args.Add("--tor-only");
                    finalSocksPort = cfg.AetherTorSocksPort;
                }
                else if (cfg.TorStyle == TorRoutingStyle.WarpThenTor)
                {
                    args.Add("--tor");
                    args.Add("--bind");
                    args.Add($"127.0.0.1:{cfg.AetherSocksPort}");
                    finalSocksPort = cfg.AetherTorSocksPort;
                }
                else // TorThenWarp
                {
                    args.Add("--tor-reverse");
                    args.Add("--bind");
                    args.Add($"127.0.0.1:{cfg.AetherSocksPort}");
                    finalSocksPort = cfg.AetherSocksPort;
                }
                break;

            default:
                throw new ArgumentOutOfRangeException();
        }

        log("Starting Aether v2.4+ core...");
        supervisor.StartManaged(exePath, args, AppPaths.CoresDir, m => log($"[aether] {m}"));
        return finalSocksPort;
    }
}
