namespace Q99.Models;

public enum CoreMode
{
    AetherOnly,
    PsiphonOnly,
    TorViaAether,
    ChainedPsiphonFirst
}

public enum AetherProtocol
{
    MasqueH3,
    MasqueH2,
    WireGuard,
    Gool,
    GoolClassic,
    NestedMasque
}

public enum TorRoutingStyle
{
    WarpThenTor,
    TorThenWarp,
    TorOnly
}

public sealed class Q99Settings
{
    public bool IsDarkMode { get; set; } = false;

    public CoreMode Mode { get; set; } = CoreMode.AetherOnly;
    public AetherProtocol AetherProto { get; set; } = AetherProtocol.MasqueH3;
    public TorRoutingStyle TorStyle { get; set; } = TorRoutingStyle.WarpThenTor;

    public string ScanMode { get; set; } = "balanced"; // balanced | turbo
    public bool EnableFirewallNoize { get; set; } = true;
    public bool ForceIPv4Endpoints { get; set; } = true;

    public int AetherSocksPort { get; set; } = 1819;
    public int AetherTorSocksPort { get; set; } = 1820;
    public int PsiphonSocksPort { get; set; } = 10808;

    // نام فلگ upstream proxy در aether.exe (در صورت تفاوت در aether --help تغییر دهید)
    public string AetherUpstreamFlag { get; set; } = "--upstream";
    public string PsiphonRegion { get; set; } = "";

    public bool EnableDnsLeakGuard { get; set; } = true;
    public bool BlockIpv6Traffic { get; set; } = true;

    public string GetActiveProfileTitle() => Mode switch
    {
        CoreMode.AetherOnly => AetherProto switch
        {
            AetherProtocol.MasqueH3 => "Aether (MASQUE H3)",
            AetherProtocol.MasqueH2 => "Aether (MASQUE H2)",
            AetherProtocol.WireGuard => "Aether (WireGuard)",
            AetherProtocol.Gool => "Aether (Gool)",
            AetherProtocol.GoolClassic => "Aether (Gool Classic)",
            AetherProtocol.NestedMasque => "Aether (MIM)",
            _ => "Aether"
        },
        CoreMode.PsiphonOnly => string.IsNullOrWhiteSpace(PsiphonRegion)
            ? "Psiphon (Auto)"
            : $"Psiphon ({PsiphonRegion.ToUpperInvariant()})",
        CoreMode.TorViaAether => TorStyle switch
        {
            TorRoutingStyle.WarpThenTor => "Tor (WARP → Tor)",
            TorRoutingStyle.TorThenWarp => "Tor (Tor → WARP)",
            _ => "Tor (Tor Only)"
        },
        CoreMode.ChainedPsiphonFirst => "Chained (Psiphon → Aether)",
        _ => "Q99"
    };
}
