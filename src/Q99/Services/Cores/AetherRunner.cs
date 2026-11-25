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
        string configFile = Path.Combine(AppPaths.AetherDir, "aether.toml");
        string torDir = Path.Combine(AppPaths.AetherDir, "tor");

        var args = new List<string>
        {
            "--config", configFile
        };

        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["AETHER_PERF_PROFILE"] = string.IsNullOrWhiteSpace(cfg.PerfProfile) ? "medium" : cfg.PerfProfile,
            ["AETHER_LOG_LEVEL"] = string.IsNullOrWhiteSpace(cfg.AetherLogLevel) ? "info" : cfg.AetherLogLevel,
            ["AETHER_REPROVISION"] = cfg.AutoReprovision ? "1" : "0"
        };

        bool isWarpActive = cfg.Mode != CoreMode.PsiphonOnly &&
            !(cfg.Mode == CoreMode.TorViaAether && cfg.TorStyle == TorRoutingStyle.TorOnly);

        if (isWarpActive)
        {
            // جلوگیری از قفل شدن aether.exe روی پرامپت [Y/n] در اجراهای بعدی
            args.Add(cfg.QuickReconnect ? "--quick-reconnect" : "--no-quick-reconnect");

            args.Add("--scan");
            args.Add(string.IsNullOrWhiteSpace(cfg.ScanMode) ? "balanced" : cfg.ScanMode);

            args.Add(cfg.IpMode switch
            {
                IpScanMode.IPv6 => "-6",
                IpScanMode.Dual => "--dual",
                _ => "-4"
            });

            if (!string.Equals(cfg.NoizeProfile, "auto", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(cfg.NoizeProfile))
            {
                args.Add("--noize");
                args.Add(cfg.NoizeProfile);
            }

            // انتخاب پروتکل با رعایت محدودیت TCP-Only در حالت‌های reverse
            var proto = cfg.AetherProto;
            bool requiresTcpCarrier =
                (cfg.Mode == CoreMode.TorViaAether && cfg.TorStyle == TorRoutingStyle.TorThenWarp) ||
                cfg.Mode == CoreMode.ChainedPsiphonFirst;

            if (requiresTcpCarrier && proto is AetherProtocol.WireGuard or AetherProtocol.GoolClassic or AetherProtocol.MasqueH3 or AetherProtocol.NestedMasque)
            {
                proto = proto == AetherProtocol.NestedMasque ? AetherProtocol.NestedMasqueH2 : AetherProtocol.MasqueH2;
                log("Reverse chain uses TCP carrier; automatically switched Aether transport to HTTP/2.");
            }

            switch (proto)
            {
                case AetherProtocol.MasqueH3:
                    args.Add("--masque");
                    break;
                case AetherProtocol.MasqueH2:
                    args.Add("--masque");
                    args.Add("--h2");
                    break;
                case AetherProtocol.WireGuard:
                    args.Add("--wg");
                    break;
                case AetherProtocol.Gool:
                    args.Add("--gool");
                    break;
                case AetherProtocol.GoolClassic:
                    args.Add("--gool-classic");
                    break;
                case AetherProtocol.NestedMasque:
                    args.Add("--mim");
                    break;
                case AetherProtocol.NestedMasqueH2:
                    args.Add("--mim");
                    args.Add("--h2");
                    break;
            }

            // Fragmentation & QUIC & Probes
            if (cfg.EnableFirewallNoize)
            {
                args.Add("--fragment");
                AddOpt(args, "--fragment-size", cfg.FragmentSize);
                AddOpt(args, "--fragment-delay", cfg.FragmentDelay);
            }
            if (cfg.DisableQuicV2) args.Add("--no-quic-v2");
            if (cfg.NoDataCheck) args.Add("--no-data-check");
            if (cfg.TlsVerify) args.Add("--tls-verify");

            // Endpoint Overrides & Timeouts
            AddOpt(args, "--peer", cfg.PeerOverride);
            AddOpt(args, "--h2-peer", cfg.H2PeerOverride);
            AddOpt(args, "--gool-peer", cfg.GoolInnerPeer);
            AddOpt(args, "--wiw-outer", cfg.WiwOuterPeer);
            AddOpt(args, "--wiw-inner", cfg.WiwInnerPeer);
            AddOpt(args, "--mim-outer", cfg.MimOuterPeer);
            AddOpt(args, "--mim-inner", cfg.MimInnerPeer);

            if (cfg.WgKeepaliveSecs > 0) { args.Add("--keepalive"); args.Add(cfg.WgKeepaliveSecs.ToString()); }
            if (cfg.MasqueStartupSecs > 0) { args.Add("--startup-secs"); args.Add(cfg.MasqueStartupSecs.ToString()); }
            if (cfg.ValidateSecs > 0) { args.Add("--validate-secs"); args.Add(cfg.ValidateSecs.ToString()); }
            if (cfg.ReconnectSecs > 0) { args.Add("--reconnect-secs"); args.Add(cfg.ReconnectSecs.ToString()); }

            // TLS / SNI / ECH / WARP API
            AddOpt(args, "--masque-sni", cfg.MasqueSni);

            if (cfg.EchMode == "auto")
                args.Add("--ech"); // aether --ech auto
            if (cfg.EchMode == "auto")
                args.Add("auto");
            else if (cfg.EchMode == "custom" && !string.IsNullOrWhiteSpace(cfg.EchCustomConfig))
            {
                args.Add("--ech");
                args.Add(cfg.EchCustomConfig.Trim());
            }
            AddOpt(args, "--ech-dns", cfg.EchDns);
            AddOpt(args, "--ech-domain", cfg.EchDomain);

            AddOpt(args, "--api-address", cfg.ApiAddress);
            AddOpt(args, "--api-host", cfg.ApiHost);
            AddOpt(args, "--api-sni", cfg.ApiSni);

            AddOpt(args, "--tls-groups", cfg.TlsGroups);
            AddOpt(args, "--tls-key-shares", cfg.TlsKeyShares);
            AddOpt(args, "--tls-ciphers", cfg.TlsCiphers);
            AddOpt(args, "--tls13-ciphers", cfg.Tls13Ciphers);
            AddOpt(args, "--tls-sigalgs", cfg.TlsSigAlgs);
            AddOpt(args, "--tls-cert-compression", cfg.TlsCertCompression);
            AddOpt(args, "--tls-alps", cfg.TlsAlps);
            AddOpt(args, "--tls-server-padding", cfg.TlsServerPadding);

            if (cfg.DisableGrease) args.Add("--disable-grease");
            if (cfg.EnableGreaseSigalgs) args.Add("--enable-grease-sigalgs");
            if (cfg.EnableEchGrease) args.Add("--enable-ech-grease");
            if (cfg.DisableOcspStapling) args.Add("--disable-ocsp-stapling");
            if (cfg.DisableSct) args.Add("--disable-sct");
            if (cfg.DisableSessionTicket) args.Add("--disable-session-ticket");
            if (cfg.DisableExtensionPermutation) args.Add("--disable-extension-permutation");

            // Exit & Tunnel DNS & Zero Trust
            AddOpt(args, "--exit-loc", cfg.ExitLocation);
            AddOpt(args, "--dns", cfg.TunnelDns);

            if (!string.IsNullOrWhiteSpace(cfg.TeamName))
            {
                args.Add("--team");
                args.Add(cfg.TeamName.Trim());
                AddOpt(args, "--access-token", cfg.AccessToken);
                AddOpt(args, "--access-id", cfg.AccessClientId);
                AddOpt(args, "--access-secret", cfg.AccessClientSecret);
                if (cfg.UseTeamGateway) args.Add("--gateway");
            }
        }

        // Upstream & Routing (قابل اعمال برای همه حالت‌ها)
        string upstreamFlag = string.IsNullOrWhiteSpace(cfg.AetherUpstreamFlag) ? "--upstream" : cfg.AetherUpstreamFlag.Trim();
        AddOpt(args, upstreamFlag, cfg.UpstreamProxy);
        AddOpt(args, "--route-direct", cfg.RouteDirect);
        AddOpt(args, "--route-block", cfg.RouteBlock);

        // Psiphon Settings
        if (cfg.Mode is CoreMode.PsiphonOnly or CoreMode.ChainedPsiphonFirst or CoreMode.ChainedAetherFirst)
        {
            AddOpt(args, "--psiphon-region", cfg.PsiphonRegion);
            if (cfg.PsiphonTransportMode == PsiphonMode.Cdn)
            {
                args.Add("--psiphon-mode");
                args.Add("cdn");
            }
            else if (cfg.PsiphonTransportMode == PsiphonMode.Direct)
            {
                args.Add("--psiphon-mode");
                args.Add("direct");
            }
        }

        // Tor Settings
        if (cfg.Mode == CoreMode.TorViaAether)
        {
            args.Add("--tor-dir");
            args.Add(torDir);

            if (!string.IsNullOrWhiteSpace(cfg.TorCountry))
                env["AETHER_TOR_COUNTRY"] = cfg.TorCountry.Trim();

            if (cfg.TorBridgesMode == TorBridgeMode.ForceBridges)
                args.Add("--tor-bridges");
            else if (cfg.TorBridgesMode == TorBridgeMode.NoBridges)
                args.Add("--no-tor-bridges");

            if (!string.IsNullOrWhiteSpace(cfg.TorCustomBridges))
            {
                var lines = cfg.TorCustomBridges
                    .Split(new[] { '\r', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var b in lines)
                {
                    args.Add("--tor-bridge");
                    args.Add(b);
                }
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
                args.Add("--psiphon-reverse");
                args.Add("--psiphon-bind");
                args.Add($"127.0.0.1:{cfg.PsiphonSocksPort}");
                args.Add("--bind");
                args.Add($"127.0.0.1:{cfg.AetherSocksPort}");
                finalSocksPort = cfg.AetherSocksPort;
                break;

            case CoreMode.ChainedAetherFirst:
                args.Add("--psiphon");
                args.Add("--bind");
                args.Add($"127.0.0.1:{cfg.AetherSocksPort}");
                args.Add("--psiphon-bind");
                args.Add($"127.0.0.1:{cfg.PsiphonSocksPort}");
                finalSocksPort = cfg.PsiphonSocksPort;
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
        supervisor.StartManaged(exePath, args, AppPaths.CoresDir, m => log($"[aether] {m}"), env);
        return finalSocksPort;
    }

    private static void AddOpt(List<string> args, string flag, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            args.Add(flag);
            args.Add(value.Trim());
        }
    }
}
