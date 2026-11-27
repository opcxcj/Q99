namespace Q99.Models;

public enum CoreMode
{
    AetherOnly,
    PsiphonOnly,
    TorViaAether,
    ChainedPsiphonFirst,
    ChainedAetherFirst
}

public enum AetherProtocol
{
    MasqueH3,
    MasqueH2,
    WireGuard,
    Gool,
    GoolClassic,
    NestedMasque,
    NestedMasqueH2
}

public enum TorRoutingStyle
{
    WarpThenTor,
    TorThenWarp,
    TorOnly
}

public enum IpScanMode
{
    IPv4,
    IPv6,
    Dual
}

public enum TorBridgeMode
{
    Auto,
    ForceBridges,
    NoBridges
}

public enum PsiphonMode
{
    Auto,
    Cdn,
    Direct
}

public enum AppColorTheme
{
    OceanBlue,
    Emerald,
    Violet,
    Amber,
    Crimson
}

public sealed class Q99Settings
{
    public bool IsDarkMode { get; set; } = false;
    public AppColorTheme ColorTheme { get; set; } = AppColorTheme.OceanBlue;

    // Mode & Ports
    public CoreMode Mode { get; set; } = CoreMode.AetherOnly;
    public AetherProtocol AetherProto { get; set; } = AetherProtocol.MasqueH3;
    public TorRoutingStyle TorStyle { get; set; } = TorRoutingStyle.WarpThenTor;

    public int AetherSocksPort { get; set; } = 1819;
    public int AetherTorSocksPort { get; set; } = 1820;
    public int PsiphonSocksPort { get; set; } = 10808;

    // Aether Scan & Connection
    public string ScanMode { get; set; } = "balanced"; // turbo | balanced | thorough | stealth | ironclad
    public IpScanMode IpMode { get; set; } = IpScanMode.IPv4;
    public string NoizeProfile { get; set; } = "auto"; // auto | firewall | gfw | light | balanced | aggressive | off
    public bool QuickReconnect { get; set; } = true;

    // Fragmentation & QUIC / Probes
    public bool EnableFirewallNoize { get; set; } = false; // ClientHello --fragment
    public string FragmentSize { get; set; } = "8-16";
    public string FragmentDelay { get; set; } = "2-10";
    public bool DisableQuicV2 { get; set; } = false;
    public bool NoDataCheck { get; set; } = false;

    // Endpoint Overrides & Timeouts
    public string PeerOverride { get; set; } = "";
    public string H2PeerOverride { get; set; } = "";
    public string GoolInnerPeer { get; set; } = "";
    public string WiwOuterPeer { get; set; } = "";
    public string WiwInnerPeer { get; set; } = "";
    public string MimOuterPeer { get; set; } = "";
    public string MimInnerPeer { get; set; } = "";

    public int WgKeepaliveSecs { get; set; } = 5;
    public int MasqueStartupSecs { get; set; } = 30;
    public int ValidateSecs { get; set; } = 10;
    public int ReconnectSecs { get; set; } = 2;

    // TLS, SNI, ECH & WARP API
    public string MasqueSni { get; set; } = "";
    public string EchMode { get; set; } = "off"; // off | auto | custom
    public string EchCustomConfig { get; set; } = "";
    public string EchDns { get; set; } = "";
    public string EchDomain { get; set; } = "";
    public bool TlsVerify { get; set; } = false;

    public string ApiAddress { get; set; } = "";
    public string ApiHost { get; set; } = "";
    public string ApiSni { get; set; } = "";

    public string TlsGroups { get; set; } = "";
    public string TlsKeyShares { get; set; } = "";
    public string TlsCiphers { get; set; } = "";
    public string Tls13Ciphers { get; set; } = "";
    public string TlsSigAlgs { get; set; } = "";
    public string TlsCertCompression { get; set; } = "";
    public string TlsAlps { get; set; } = ""; // "" | new | old
    public string TlsServerPadding { get; set; } = "";
    public bool DisableGrease { get; set; } = false;
    public bool EnableGreaseSigalgs { get; set; } = false;
    public bool EnableEchGrease { get; set; } = false;
    public bool DisableOcspStapling { get; set; } = false;
    public bool DisableSct { get; set; } = false;
    public bool DisableSessionTicket { get; set; } = false;
    public bool DisableExtensionPermutation { get; set; } = false;

    // Routing, Exit & Upstream
    public string ExitLocation { get; set; } = "";
    public string TunnelDns { get; set; } = "";
    public string UpstreamProxy { get; set; } = "";
    public string AetherUpstreamFlag { get; set; } = "--upstream";
    public string RouteDirect { get; set; } = "";
    public string RouteBlock { get; set; } = "";

    // Zero Trust & Performance
    public string TeamName { get; set; } = "";
    public string AccessToken { get; set; } = "";
    public string AccessClientId { get; set; } = "";
    public string AccessClientSecret { get; set; } = "";
    public bool UseTeamGateway { get; set; } = false;

    public string PerfProfile { get; set; } = "medium"; // low | medium | high
    public string AetherLogLevel { get; set; } = "info"; // error | warn | info | debug
    public bool AutoReprovision { get; set; } = true;

    // Psiphon & Tor
    public string PsiphonRegion { get; set; } = "";
    public PsiphonMode PsiphonTransportMode { get; set; } = PsiphonMode.Auto;

    public TorBridgeMode TorBridgesMode { get; set; } = TorBridgeMode.Auto;
    public bool TorUseRelays { get; set; } = false;
    public string TorCountry { get; set; } = "";
    public string TorCustomBridges { get; set; } = "";

    // Security / TUN Leak Guard
    public bool EnableDnsLeakGuard { get; set; } = true;
    public bool BlockIpv6Traffic { get; set; } = true;

    public static int SanitizePort(int port, int fallback) =>
        port is >= 1024 and <= 65535 ? port : fallback;

    public string GetActiveProfileTitle() => Mode switch
    {
        CoreMode.AetherOnly => GetAetherProtoLabel(),
        CoreMode.PsiphonOnly => string.IsNullOrWhiteSpace(PsiphonRegion)
            ? "Psiphon (Auto)"
            : $"Psiphon ({PsiphonRegion.Trim().ToUpperInvariant()})",
        CoreMode.TorViaAether => TorStyle switch
        {
            TorRoutingStyle.WarpThenTor => "Tor (WARP → Tor)",
            TorRoutingStyle.TorThenWarp => "Tor (Tor → WARP)",
            _ => "Tor (Tor Only)"
        },
        CoreMode.ChainedPsiphonFirst => "Chained (Psiphon → Aether)",
        CoreMode.ChainedAetherFirst => "Chained (Aether → Psiphon)",
        _ => "Q99"
    };

    private string GetAetherProtoLabel() => AetherProto switch
    {
        AetherProtocol.MasqueH3 => "Aether (MASQUE H3)",
        AetherProtocol.MasqueH2 => "Aether (MASQUE H2)",
        AetherProtocol.WireGuard => "Aether (WireGuard)",
        AetherProtocol.Gool => "Aether (Gool)",
        AetherProtocol.GoolClassic => "Aether (Gool Classic)",
        AetherProtocol.NestedMasque => "Aether (MIM H3)",
        AetherProtocol.NestedMasqueH2 => "Aether (MIM H2)",
        _ => "Aether"
    };
}
