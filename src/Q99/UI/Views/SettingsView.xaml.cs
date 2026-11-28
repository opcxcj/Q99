using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Cores;

namespace Q99.UI.Views;

public partial class SettingsView : UserControl
{
    private sealed record CountryOption(string Code, string Label)
    {
        public override string ToString() => Label;
    }

    private static readonly CountryOption[] PsiphonCountries =
    {
        new("", "Auto (Best)"),
        new("DE", "DE — Germany"),
        new("US", "US — United States"),
        new("NL", "NL — Netherlands"),
        new("GB", "GB — United Kingdom"),
        new("CH", "CH — Switzerland"),
        new("SE", "SE — Sweden"),
        new("FI", "FI — Finland"),
        new("NO", "NO — Norway"),
        new("FR", "FR — France"),
        new("CA", "CA — Canada"),
        new("SG", "SG — Singapore"),
        new("JP", "JP — Japan"),
        new("AU", "AU — Australia"),
        new("AT", "AT — Austria"),
        new("BE", "BE — Belgium"),
        new("BG", "BG — Bulgaria"),
        new("BR", "BR — Brazil"),
        new("CZ", "CZ — Czechia"),
        new("DK", "DK — Denmark"),
        new("EE", "EE — Estonia"),
        new("ES", "ES — Spain"),
        new("HK", "HK — Hong Kong"),
        new("HR", "HR — Croatia"),
        new("HU", "HU — Hungary"),
        new("ID", "ID — Indonesia"),
        new("IE", "IE — Ireland"),
        new("IN", "IN — India"),
        new("IT", "IT — Italy"),
        new("KR", "KR — South Korea"),
        new("LV", "LV — Latvia"),
        new("PL", "PL — Poland"),
        new("PT", "PT — Portugal"),
        new("RO", "RO — Romania"),
        new("RS", "RS — Serbia"),
        new("SK", "SK — Slovakia"),
        new("TR", "TR — Turkey"),
        new("AE", "AE — UAE"),
        new("UA", "UA — Ukraine")
    };

    private static readonly CountryOption[] TorExitCountries =
    {
        new("", "Auto (Any)"),
        new("DE", "DE — Germany"),
        new("NL", "NL — Netherlands"),
        new("CH", "CH — Switzerland"),
        new("SE", "SE — Sweden"),
        new("FI", "FI — Finland"),
        new("NO", "NO — Norway"),
        new("FR", "FR — France"),
        new("GB", "GB — United Kingdom"),
        new("US", "US — United States"),
        new("CA", "CA — Canada"),
        new("AT", "AT — Austria"),
        new("LU", "LU — Luxembourg"),
        new("IS", "IS — Iceland"),
        new("PL", "PL — Poland"),
        new("RO", "RO — Romania"),
        new("CZ", "CZ — Czechia"),
        new("BG", "BG — Bulgaria"),
        new("ES", "ES — Spain"),
        new("IT", "IT — Italy"),
        new("JP", "JP — Japan"),
        new("SG", "SG — Singapore"),
        new("AU", "AU — Australia"),
        new("MD", "MD — Moldova"),
        new("UA", "UA — Ukraine")
    };

    private static readonly string[] ScanModes = { "turbo", "balanced", "thorough", "stealth", "ironclad" };
    private static readonly string[] NoizeProfiles = { "auto", "firewall", "gfw", "light", "balanced", "aggressive", "off" };
    private static readonly string[] EchModes = { "off", "auto", "custom" };
    private static readonly string[] AlpsModes = { "", "new", "old" };
    private static readonly string[] PerfProfiles = { "low", "medium", "high" };
    private static readonly string[] LogLevels = { "error", "warn", "info", "debug" };

    private readonly Q99Settings _settings;
    private readonly TunnelOrchestrator _orchestrator;
    private readonly Action _onChanged;
    private readonly Action _onThemeChanged;
    private readonly DispatcherTimer _logTimer;
    private readonly DispatcherTimer _saveDebounceTimer;

    private bool _loading = true;
    private bool _logsDirty = true;
    private bool _settingsDirty;

    public SettingsView(
        Q99Settings settings,
        TunnelOrchestrator orchestrator,
        Action onChanged,
        Action onThemeChanged)
    {
        InitializeComponent();
        _settings = settings;
        _orchestrator = orchestrator;
        _onChanged = onChanged;
        _onThemeChanged = onThemeChanged;

        CmbPsiphonRegion.ItemsSource = PsiphonCountries;
        CmbTorExitCountry.ItemsSource = TorExitCountries;

        _logTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _logTimer.Tick += (_, _) =>
        {
            _logTimer.Stop();
            if (IsVisible && _logsDirty)
                RefreshLogs();
        };

        _saveDebounceTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _saveDebounceTimer.Tick += (_, _) => FlushSave();

        _orchestrator.LogsUpdated += OnLogsUpdated;
        _orchestrator.StateChanged += OnStateChanged;

        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible && _logsDirty)
                RefreshLogs();
            else if (!IsVisible)
                FlushSave();
        };

        Unloaded += (_, _) =>
        {
            _logTimer.Stop();
            FlushSave();
        };

        LoadFromSettings();
        UpdateSettingsLockState(_orchestrator.State);
    }

    public void SyncThemeSelection()
    {
        _loading = true;
        ChkDarkMode.IsChecked = _settings.IsDarkMode;
        UpdatePaletteVisibility();
        HighlightSelectedColorButtons();
        _loading = false;
    }

    public void ScrollToLogs()
    {
        RefreshLogs();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => SettingsScroll.ScrollToEnd());
    }

    private void OnStateChanged(ConnectionState state)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        Dispatcher.BeginInvoke(() => UpdateSettingsLockState(state));
    }

    private void UpdateSettingsLockState(ConnectionState state)
    {
        bool unlocked = state == ConnectionState.Disconnected;
        CoreSettingsGroup.IsEnabled = unlocked;
        CoreSettingsGroup.Opacity = unlocked ? 1.0 : 0.58;
        BtnClearCache.IsEnabled = unlocked;
        BtnResetTor.IsEnabled = unlocked;
        ConnectedLockBanner.Visibility = unlocked ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnLogsUpdated()
    {
        _logsDirty = true;
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;

        Dispatcher.BeginInvoke(() =>
        {
            if (IsVisible && !_logTimer.IsEnabled)
                _logTimer.Start();
        });
    }

    private void LoadFromSettings()
    {
        _loading = true;

        ChkDarkMode.IsChecked = _settings.IsDarkMode;
        UpdatePaletteVisibility();
        HighlightSelectedColorButtons();

        CmbCoreMode.SelectedIndex = Math.Clamp((int)_settings.Mode, 0, CmbCoreMode.Items.Count - 1);
        CmbAetherProto.SelectedIndex = Math.Clamp((int)_settings.AetherProto, 0, CmbAetherProto.Items.Count - 1);
        CmbScanMode.SelectedIndex = IndexOfOrDefault(ScanModes, _settings.ScanMode, 1);
        CmbIpMode.SelectedIndex = Math.Clamp((int)_settings.IpMode, 0, CmbIpMode.Items.Count - 1);
        CmbNoizeProfile.SelectedIndex = IndexOfOrDefault(NoizeProfiles, _settings.NoizeProfile, 0);
        ChkQuickReconnect.IsChecked = _settings.QuickReconnect;

        ChkFragment.IsChecked = _settings.EnableFirewallNoize;
        TxtFragmentSize.Text = _settings.FragmentSize;
        TxtFragmentDelay.Text = _settings.FragmentDelay;
        ChkDisableQuicV2.IsChecked = _settings.DisableQuicV2;
        ChkNoDataCheck.IsChecked = _settings.NoDataCheck;

        TxtPeer.Text = _settings.PeerOverride;
        TxtH2Peer.Text = _settings.H2PeerOverride;
        TxtGoolPeer.Text = _settings.GoolInnerPeer;
        TxtWiwOuter.Text = _settings.WiwOuterPeer;
        TxtWiwInner.Text = _settings.WiwInnerPeer;
        TxtMimOuter.Text = _settings.MimOuterPeer;
        TxtMimInner.Text = _settings.MimInnerPeer;
        TxtKeepalive.Text = _settings.WgKeepaliveSecs.ToString(CultureInfo.InvariantCulture);
        TxtStartupSecs.Text = _settings.MasqueStartupSecs.ToString(CultureInfo.InvariantCulture);
        TxtValidateSecs.Text = _settings.ValidateSecs.ToString(CultureInfo.InvariantCulture);
        TxtReconnectSecs.Text = _settings.ReconnectSecs.ToString(CultureInfo.InvariantCulture);

        TxtMasqueSni.Text = _settings.MasqueSni;
        CmbEchMode.SelectedIndex = IndexOfOrDefault(EchModes, _settings.EchMode, 0);
        TxtEchCustom.Text = _settings.EchCustomConfig;
        TxtEchDns.Text = _settings.EchDns;
        TxtEchDomain.Text = _settings.EchDomain;
        ChkTlsVerify.IsChecked = _settings.TlsVerify;

        TxtApiAddress.Text = _settings.ApiAddress;
        TxtApiHost.Text = _settings.ApiHost;
        TxtApiSni.Text = _settings.ApiSni;
        TxtTlsGroups.Text = _settings.TlsGroups;
        TxtTlsKeyShares.Text = _settings.TlsKeyShares;
        TxtTlsCiphers.Text = _settings.TlsCiphers;
        TxtTls13Ciphers.Text = _settings.Tls13Ciphers;
        TxtTlsSigAlgs.Text = _settings.TlsSigAlgs;
        TxtTlsCertComp.Text = _settings.TlsCertCompression;
        CmbTlsAlps.SelectedIndex = IndexOfOrDefault(AlpsModes, _settings.TlsAlps, 0);
        TxtTlsPadding.Text = _settings.TlsServerPadding;
        ChkDisableGrease.IsChecked = _settings.DisableGrease;
        ChkEnableGreaseSigalgs.IsChecked = _settings.EnableGreaseSigalgs;
        ChkEnableEchGrease.IsChecked = _settings.EnableEchGrease;
        ChkDisableOcsp.IsChecked = _settings.DisableOcspStapling;
        ChkDisableSct.IsChecked = _settings.DisableSct;
        ChkDisableSessionTicket.IsChecked = _settings.DisableSessionTicket;
        ChkDisableExtPerm.IsChecked = _settings.DisableExtensionPermutation;

        TxtExitLoc.Text = _settings.ExitLocation;
        TxtTunnelDns.Text = _settings.TunnelDns;
        TxtUpstream.Text = _settings.UpstreamProxy;
        TxtRouteDirect.Text = _settings.RouteDirect;
        TxtRouteBlock.Text = _settings.RouteBlock;

        TxtTeamName.Text = _settings.TeamName;
        TxtAccessToken.Text = _settings.AccessToken;
        TxtAccessId.Text = _settings.AccessClientId;
        TxtAccessSecret.Text = _settings.AccessClientSecret;
        ChkTeamGateway.IsChecked = _settings.UseTeamGateway;
        CmbPerfProfile.SelectedIndex = IndexOfOrDefault(PerfProfiles, _settings.PerfProfile, 1);
        CmbAetherLogLevel.SelectedIndex = IndexOfOrDefault(LogLevels, _settings.AetherLogLevel, 2);
        ChkAutoReprovision.IsChecked = _settings.AutoReprovision;

        CmbPsiphonRegion.SelectedIndex = FindCountryIndex(PsiphonCountries, _settings.PsiphonRegion);
        CmbPsiphonMode.SelectedIndex = Math.Clamp((int)_settings.PsiphonTransportMode, 0, CmbPsiphonMode.Items.Count - 1);

        CmbTorExitCountry.SelectedIndex = FindCountryIndex(TorExitCountries, _settings.TorExitCountry);
        CmbTorBridge.SelectedIndex = Math.Clamp((int)_settings.TorBridgeMode, 0, CmbTorBridge.Items.Count - 1);
        TxtTorBridges.Text = _settings.TorCustomBridges;
        UpdateCustomBridgeVisibility();

        ChkDnsGuard.IsChecked = _settings.EnableDnsLeakGuard;
        ChkBlockIpv6.IsChecked = _settings.BlockIpv6Traffic;

        _loading = false;
    }

    private void OnThemeControlChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.IsDarkMode = ChkDarkMode.IsChecked == true;
        UpdatePaletteVisibility();
        _onThemeChanged();
        HighlightSelectedColorButtons();
    }

    private void BtnLightColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag && Enum.TryParse<AppColorTheme>(tag, out var theme))
        {
            _settings.ColorTheme = theme;
            _onThemeChanged();
            HighlightSelectedColorButtons();
        }
    }

    private void BtnDarkColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag && Enum.TryParse<DarkAppColorTheme>(tag, out var theme))
        {
            _settings.DarkColorTheme = theme;
            _onThemeChanged();
            HighlightSelectedColorButtons();
        }
    }

    private void UpdatePaletteVisibility()
    {
        LightPalettePanel.Visibility = _settings.IsDarkMode ? Visibility.Collapsed : Visibility.Visible;
        DarkPalettePanel.Visibility = _settings.IsDarkMode ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateCustomBridgeVisibility()
    {
        PanelCustomBridges.Visibility = CmbTorBridge.SelectedIndex == (int)TorBridgeType.Custom
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void HighlightSelectedColorButtons()
    {
        var res = Application.Current.Resources;
        var accent = (Brush)res["AccentBrush"];
        var accentSoft = (Brush)res["AccentSoftBrush"];
        var surfaceAlt = (Brush)res["SurfaceAltBrush"];
        var border = (Brush)res["BorderBrush"];

        Button[] lightButtons = { BtnThemeOcean, BtnThemeEmerald, BtnThemeViolet, BtnThemeAmber, BtnThemeCrimson };
        foreach (var btn in lightButtons)
        {
            bool selected = string.Equals(btn.Tag?.ToString(), _settings.ColorTheme.ToString(), StringComparison.Ordinal);
            btn.BorderBrush = selected ? accent : border;
            btn.Background = selected ? accentSoft : surfaceAlt;
        }

        Button[] darkButtons = { BtnDarkWhite, BtnDarkCyan, BtnDarkMint, BtnDarkViolet, BtnDarkGold, BtnDarkRose };
        foreach (var btn in darkButtons)
        {
            bool selected = string.Equals(btn.Tag?.ToString(), _settings.DarkColorTheme.ToString(), StringComparison.Ordinal);
            btn.BorderBrush = selected ? accent : border;
            btn.Background = selected ? accentSoft : surfaceAlt;
        }
    }

    private void OnAnyChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        var oldMode = _settings.Mode;
        var oldProto = _settings.AetherProto;
        var oldIp = _settings.IpMode;

        _settings.Mode = (CoreMode)Math.Max(0, CmbCoreMode.SelectedIndex);
        _settings.AetherProto = (AetherProtocol)Math.Max(0, CmbAetherProto.SelectedIndex);
        _settings.ScanMode = ValueAt(ScanModes, CmbScanMode.SelectedIndex, "balanced");
        _settings.IpMode = (IpScanMode)Math.Max(0, CmbIpMode.SelectedIndex);
        _settings.NoizeProfile = ValueAt(NoizeProfiles, CmbNoizeProfile.SelectedIndex, "auto");
        _settings.QuickReconnect = ChkQuickReconnect.IsChecked == true;

        _settings.EnableFirewallNoize = ChkFragment.IsChecked == true;
        _settings.FragmentSize = TxtFragmentSize.Text.Trim();
        _settings.FragmentDelay = TxtFragmentDelay.Text.Trim();
        _settings.DisableQuicV2 = ChkDisableQuicV2.IsChecked == true;
        _settings.NoDataCheck = ChkNoDataCheck.IsChecked == true;

        _settings.PeerOverride = TxtPeer.Text.Trim();
        _settings.H2PeerOverride = TxtH2Peer.Text.Trim();
        _settings.GoolInnerPeer = TxtGoolPeer.Text.Trim();
        _settings.WiwOuterPeer = TxtWiwOuter.Text.Trim();
        _settings.WiwInnerPeer = TxtWiwInner.Text.Trim();
        _settings.MimOuterPeer = TxtMimOuter.Text.Trim();
        _settings.MimInnerPeer = TxtMimInner.Text.Trim();
        _settings.WgKeepaliveSecs = ParsePositiveInt(TxtKeepalive.Text, 5);
        _settings.MasqueStartupSecs = ParsePositiveInt(TxtStartupSecs.Text, 30);
        _settings.ValidateSecs = ParsePositiveInt(TxtValidateSecs.Text, 10);
        _settings.ReconnectSecs = ParsePositiveInt(TxtReconnectSecs.Text, 2);

        _settings.MasqueSni = TxtMasqueSni.Text.Trim();
        _settings.EchMode = ValueAt(EchModes, CmbEchMode.SelectedIndex, "off");
        _settings.EchCustomConfig = TxtEchCustom.Text.Trim();
        _settings.EchDns = TxtEchDns.Text.Trim();
        _settings.EchDomain = TxtEchDomain.Text.Trim();
        _settings.TlsVerify = ChkTlsVerify.IsChecked == true;

        _settings.ApiAddress = TxtApiAddress.Text.Trim();
        _settings.ApiHost = TxtApiHost.Text.Trim();
        _settings.ApiSni = TxtApiSni.Text.Trim();
        _settings.TlsGroups = TxtTlsGroups.Text.Trim();
        _settings.TlsKeyShares = TxtTlsKeyShares.Text.Trim();
        _settings.TlsCiphers = TxtTlsCiphers.Text.Trim();
        _settings.Tls13Ciphers = TxtTls13Ciphers.Text.Trim();
        _settings.TlsSigAlgs = TxtTlsSigAlgs.Text.Trim();
        _settings.TlsCertCompression = TxtTlsCertComp.Text.Trim();
        _settings.TlsAlps = ValueAt(AlpsModes, CmbTlsAlps.SelectedIndex, "");
        _settings.TlsServerPadding = TxtTlsPadding.Text.Trim();
        _settings.DisableGrease = ChkDisableGrease.IsChecked == true;
        _settings.EnableGreaseSigalgs = ChkEnableGreaseSigalgs.IsChecked == true;
        _settings.EnableEchGrease = ChkEnableEchGrease.IsChecked == true;
        _settings.DisableOcspStapling = ChkDisableOcsp.IsChecked == true;
        _settings.DisableSct = ChkDisableSct.IsChecked == true;
        _settings.DisableSessionTicket = ChkDisableSessionTicket.IsChecked == true;
        _settings.DisableExtensionPermutation = ChkDisableExtPerm.IsChecked == true;

        _settings.ExitLocation = TxtExitLoc.Text.Trim();
        _settings.TunnelDns = TxtTunnelDns.Text.Trim();
        _settings.UpstreamProxy = TxtUpstream.Text.Trim();
        _settings.RouteDirect = TxtRouteDirect.Text.Trim();
        _settings.RouteBlock = TxtRouteBlock.Text.Trim();

        _settings.TeamName = TxtTeamName.Text.Trim();
        _settings.AccessToken = TxtAccessToken.Text.Trim();
        _settings.AccessClientId = TxtAccessId.Text.Trim();
        _settings.AccessClientSecret = TxtAccessSecret.Text.Trim();
        _settings.UseTeamGateway = ChkTeamGateway.IsChecked == true;
        _settings.PerfProfile = ValueAt(PerfProfiles, CmbPerfProfile.SelectedIndex, "medium");
        _settings.AetherLogLevel = ValueAt(LogLevels, CmbAetherLogLevel.SelectedIndex, "info");
        _settings.AutoReprovision = ChkAutoReprovision.IsChecked == true;

        _settings.PsiphonRegion = (CmbPsiphonRegion.SelectedItem as CountryOption)?.Code ?? "";
        _settings.PsiphonTransportMode = (PsiphonMode)Math.Max(0, CmbPsiphonMode.SelectedIndex);

        _settings.TorExitCountry = (CmbTorExitCountry.SelectedItem as CountryOption)?.Code ?? "";
        _settings.TorBridgeMode = (TorBridgeType)Math.Max(0, CmbTorBridge.SelectedIndex);
        _settings.TorCustomBridges = TxtTorBridges.Text;
        UpdateCustomBridgeVisibility();

        _settings.EnableDnsLeakGuard = ChkDnsGuard.IsChecked == true;
        _settings.BlockIpv6Traffic = ChkBlockIpv6.IsChecked == true;

        if (oldMode != _settings.Mode || oldProto != _settings.AetherProto || oldIp != _settings.IpMode)
            _orchestrator.ClearGatewayCache(silent: true);

        _settingsDirty = true;
        _saveDebounceTimer.Stop();
        _saveDebounceTimer.Start();
    }

    private void FlushSave()
    {
        _saveDebounceTimer.Stop();
        if (_settingsDirty)
        {
            _settingsDirty = false;
            _onChanged();
        }
    }

    private void RefreshLogs()
    {
        _logsDirty = false;
        TxtLogs.Text = _orchestrator.GetLogsSnapshot();
        TxtLogs.ScrollToEnd();
    }

    private void BtnOpenCores_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(AppPaths.CoresDir);
        Process.Start(new ProcessStartInfo("explorer.exe", AppPaths.CoresDir) { UseShellExecute = true });
    }

    private void BtnClearCache_Click(object sender, RoutedEventArgs e)
    {
        int count = _orchestrator.ClearGatewayCache();
        MessageBox.Show($"Cleared {count} cached gateway file(s).", "Q99", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnResetTor_Click(object sender, RoutedEventArgs e)
    {
        bool cleared = TorRunner.ClearStateDirectory();
        MessageBox.Show(
            cleared ? "Tor state cache cleared." : "Tor state cache is already empty.",
            "Q99",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void BtnCopyLogs_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(_orchestrator.GetLogsSnapshot());
    }

    private static int FindCountryIndex(CountryOption[] list, string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return 0;
        int idx = Array.FindIndex(list, c => string.Equals(c.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
        return idx >= 0 ? idx : 0;
    }

    private static int IndexOfOrDefault(string[] arr, string? val, int fallback)
    {
        if (string.IsNullOrWhiteSpace(val)) return fallback;
        int idx = Array.FindIndex(arr, x => string.Equals(x, val, StringComparison.OrdinalIgnoreCase));
        return idx >= 0 ? idx : fallback;
    }

    private static string ValueAt(string[] arr, int index, string fallback) =>
        index >= 0 && index < arr.Length ? arr[index] : fallback;

    private static int ParsePositiveInt(string? text, int fallback) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0 ? n : fallback;
}using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Cores;

namespace Q99.UI.Views;

public partial class SettingsView : UserControl
{
    private sealed record CountryOption(string Code, string Label)
    {
        public override string ToString() => Label;
    }

    private static readonly CountryOption[] PsiphonCountries =
    {
        new("", "Auto (Best)"),
        new("DE", "DE — Germany"),
        new("US", "US — United States"),
        new("NL", "NL — Netherlands"),
        new("GB", "GB — United Kingdom"),
        new("CH", "CH — Switzerland"),
        new("SE", "SE — Sweden"),
        new("FI", "FI — Finland"),
        new("NO", "NO — Norway"),
        new("FR", "FR — France"),
        new("CA", "CA — Canada"),
        new("SG", "SG — Singapore"),
        new("JP", "JP — Japan"),
        new("AU", "AU — Australia"),
        new("AT", "AT — Austria"),
        new("BE", "BE — Belgium"),
        new("BG", "BG — Bulgaria"),
        new("BR", "BR — Brazil"),
        new("CZ", "CZ — Czechia"),
        new("DK", "DK — Denmark"),
        new("EE", "EE — Estonia"),
        new("ES", "ES — Spain"),
        new("HK", "HK — Hong Kong"),
        new("HR", "HR — Croatia"),
        new("HU", "HU — Hungary"),
        new("ID", "ID — Indonesia"),
        new("IE", "IE — Ireland"),
        new("IN", "IN — India"),
        new("IT", "IT — Italy"),
        new("KR", "KR — South Korea"),
        new("LV", "LV — Latvia"),
        new("PL", "PL — Poland"),
        new("PT", "PT — Portugal"),
        new("RO", "RO — Romania"),
        new("RS", "RS — Serbia"),
        new("SK", "SK — Slovakia"),
        new("TR", "TR — Turkey"),
        new("AE", "AE — UAE"),
        new("UA", "UA — Ukraine")
    };

    private static readonly CountryOption[] TorExitCountries =
    {
        new("", "Auto (Any)"),
        new("DE", "DE — Germany"),
        new("NL", "NL — Netherlands"),
        new("CH", "CH — Switzerland"),
        new("SE", "SE — Sweden"),
        new("FI", "FI — Finland"),
        new("NO", "NO — Norway"),
        new("FR", "FR — France"),
        new("GB", "GB — United Kingdom"),
        new("US", "US — United States"),
        new("CA", "CA — Canada"),
        new("AT", "AT — Austria"),
        new("LU", "LU — Luxembourg"),
        new("IS", "IS — Iceland"),
        new("PL", "PL — Poland"),
        new("RO", "RO — Romania"),
        new("CZ", "CZ — Czechia"),
        new("BG", "BG — Bulgaria"),
        new("ES", "ES — Spain"),
        new("IT", "IT — Italy"),
        new("JP", "JP — Japan"),
        new("SG", "SG — Singapore"),
        new("AU", "AU — Australia"),
        new("MD", "MD — Moldova"),
        new("UA", "UA — Ukraine")
    };

    private static readonly string[] ScanModes = { "turbo", "balanced", "thorough", "stealth", "ironclad" };
    private static readonly string[] NoizeProfiles = { "auto", "firewall", "gfw", "light", "balanced", "aggressive", "off" };
    private static readonly string[] EchModes = { "off", "auto", "custom" };
    private static readonly string[] AlpsModes = { "", "new", "old" };
    private static readonly string[] PerfProfiles = { "low", "medium", "high" };
    private static readonly string[] LogLevels = { "error", "warn", "info", "debug" };

    private readonly Q99Settings _settings;
    private readonly TunnelOrchestrator _orchestrator;
    private readonly Action _onChanged;
    private readonly Action _onThemeChanged;
    private readonly DispatcherTimer _logTimer;
    private readonly DispatcherTimer _saveDebounceTimer;

    private bool _loading = true;
    private bool _logsDirty = true;
    private bool _settingsDirty;

    public SettingsView(
        Q99Settings settings,
        TunnelOrchestrator orchestrator,
        Action onChanged,
        Action onThemeChanged)
    {
        InitializeComponent();
        _settings = settings;
        _orchestrator = orchestrator;
        _onChanged = onChanged;
        _onThemeChanged = onThemeChanged;

        CmbPsiphonRegion.ItemsSource = PsiphonCountries;
        CmbTorExitCountry.ItemsSource = TorExitCountries;

        _logTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _logTimer.Tick += (_, _) =>
        {
            _logTimer.Stop();
            if (IsVisible && _logsDirty)
                RefreshLogs();
        };

        _saveDebounceTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _saveDebounceTimer.Tick += (_, _) => FlushSave();

        _orchestrator.LogsUpdated += OnLogsUpdated;
        _orchestrator.StateChanged += OnStateChanged;

        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible && _logsDirty)
                RefreshLogs();
            else if (!IsVisible)
                FlushSave();
        };

        Unloaded += (_, _) =>
        {
            _logTimer.Stop();
            FlushSave();
        };

        LoadFromSettings();
        UpdateSettingsLockState(_orchestrator.State);
    }

    public void SyncThemeSelection()
    {
        _loading = true;
        ChkDarkMode.IsChecked = _settings.IsDarkMode;
        UpdatePaletteVisibility();
        HighlightSelectedColorButtons();
        _loading = false;
    }

    public void ScrollToLogs()
    {
        RefreshLogs();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => SettingsScroll.ScrollToEnd());
    }

    private void OnStateChanged(ConnectionState state)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        Dispatcher.BeginInvoke(() => UpdateSettingsLockState(state));
    }

    private void UpdateSettingsLockState(ConnectionState state)
    {
        bool unlocked = state == ConnectionState.Disconnected;
        CoreSettingsGroup.IsEnabled = unlocked;
        CoreSettingsGroup.Opacity = unlocked ? 1.0 : 0.58;
        BtnClearCache.IsEnabled = unlocked;
        ConnectedLockBanner.Visibility = unlocked ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnLogsUpdated()
    {
        _logsDirty = true;
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;

        Dispatcher.BeginInvoke(() =>
        {
            if (IsVisible && !_logTimer.IsEnabled)
                _logTimer.Start();
        });
    }

    private void LoadFromSettings()
    {
        _loading = true;

        ChkDarkMode.IsChecked = _settings.IsDarkMode;
        UpdatePaletteVisibility();
        HighlightSelectedColorButtons();

        CmbCoreMode.SelectedIndex = Math.Clamp((int)_settings.Mode, 0, CmbCoreMode.Items.Count - 1);
        CmbAetherProto.SelectedIndex = Math.Clamp((int)_settings.AetherProto, 0, CmbAetherProto.Items.Count - 1);
        CmbScanMode.SelectedIndex = IndexOfOrDefault(ScanModes, _settings.ScanMode, 1);
        CmbIpMode.SelectedIndex = Math.Clamp((int)_settings.IpMode, 0, CmbIpMode.Items.Count - 1);
        CmbNoizeProfile.SelectedIndex = IndexOfOrDefault(NoizeProfiles, _settings.NoizeProfile, 0);
        ChkQuickReconnect.IsChecked = _settings.QuickReconnect;

        ChkFragment.IsChecked = _settings.EnableFirewallNoize;
        TxtFragmentSize.Text = _settings.FragmentSize;
        TxtFragmentDelay.Text = _settings.FragmentDelay;
        ChkDisableQuicV2.IsChecked = _settings.DisableQuicV2;
        ChkNoDataCheck.IsChecked = _settings.NoDataCheck;

        TxtPeer.Text = _settings.PeerOverride;
        TxtH2Peer.Text = _settings.H2PeerOverride;
        TxtGoolPeer.Text = _settings.GoolInnerPeer;
        TxtWiwOuter.Text = _settings.WiwOuterPeer;
        TxtWiwInner.Text = _settings.WiwInnerPeer;
        TxtMimOuter.Text = _settings.MimOuterPeer;
        TxtMimInner.Text = _settings.MimInnerPeer;
        TxtKeepalive.Text = _settings.WgKeepaliveSecs.ToString(CultureInfo.InvariantCulture);
        TxtStartupSecs.Text = _settings.MasqueStartupSecs.ToString(CultureInfo.InvariantCulture);
        TxtValidateSecs.Text = _settings.ValidateSecs.ToString(CultureInfo.InvariantCulture);
        TxtReconnectSecs.Text = _settings.ReconnectSecs.ToString(CultureInfo.InvariantCulture);

        TxtMasqueSni.Text = _settings.MasqueSni;
        CmbEchMode.SelectedIndex = IndexOfOrDefault(EchModes, _settings.EchMode, 0);
        TxtEchCustom.Text = _settings.EchCustomConfig;
        TxtEchDns.Text = _settings.EchDns;
        TxtEchDomain.Text = _settings.EchDomain;
        ChkTlsVerify.IsChecked = _settings.TlsVerify;

        TxtApiAddress.Text = _settings.ApiAddress;
        TxtApiHost.Text = _settings.ApiHost;
        TxtApiSni.Text = _settings.ApiSni;
        TxtTlsGroups.Text = _settings.TlsGroups;
        TxtTlsKeyShares.Text = _settings.TlsKeyShares;
        TxtTlsCiphers.Text = _settings.TlsCiphers;
        TxtTls13Ciphers.Text = _settings.Tls13Ciphers;
        TxtTlsSigAlgs.Text = _settings.TlsSigAlgs;
        TxtTlsCertComp.Text = _settings.TlsCertCompression;
        CmbTlsAlps.SelectedIndex = IndexOfOrDefault(AlpsModes, _settings.TlsAlps, 0);
        TxtTlsPadding.Text = _settings.TlsServerPadding;
        ChkDisableGrease.IsChecked = _settings.DisableGrease;
        ChkEnableGreaseSigalgs.IsChecked = _settings.EnableGreaseSigalgs;
        ChkEnableEchGrease.IsChecked = _settings.EnableEchGrease;
        ChkDisableOcsp.IsChecked = _settings.DisableOcspStapling;
        ChkDisableSct.IsChecked = _settings.DisableSct;
        ChkDisableSessionTicket.IsChecked = _settings.DisableSessionTicket;
        ChkDisableExtPerm.IsChecked = _settings.DisableExtensionPermutation;

        TxtExitLoc.Text = _settings.ExitLocation;
        TxtTunnelDns.Text = _settings.TunnelDns;
        TxtUpstream.Text = _settings.UpstreamProxy;
        TxtRouteDirect.Text = _settings.RouteDirect;
        TxtRouteBlock.Text = _settings.RouteBlock;

        TxtTeamName.Text = _settings.TeamName;
        TxtAccessToken.Text = _settings.AccessToken;
        TxtAccessId.Text = _settings.AccessClientId;
        TxtAccessSecret.Text = _settings.AccessClientSecret;
        ChkTeamGateway.IsChecked = _settings.UseTeamGateway;
        CmbPerfProfile.SelectedIndex = IndexOfOrDefault(PerfProfiles, _settings.PerfProfile, 1);
        CmbAetherLogLevel.SelectedIndex = IndexOfOrDefault(LogLevels, _settings.AetherLogLevel, 2);
        ChkAutoReprovision.IsChecked = _settings.AutoReprovision;

        CmbPsiphonRegion.SelectedIndex = FindCountryIndex(PsiphonCountries, _settings.PsiphonRegion);
        CmbPsiphonMode.SelectedIndex = Math.Clamp((int)_settings.PsiphonTransportMode, 0, CmbPsiphonMode.Items.Count - 1);

        CmbTorExitCountry.SelectedIndex = FindCountryIndex(TorExitCountries, _settings.TorExitCountry);
        CmbTorBridge.SelectedIndex = Math.Clamp((int)_settings.TorBridgeMode, 0, CmbTorBridge.Items.Count - 1);
        TxtTorBridges.Text = _settings.TorCustomBridges;

        ChkDnsGuard.IsChecked = _settings.EnableDnsLeakGuard;
        ChkBlockIpv6.IsChecked = _settings.BlockIpv6Traffic;

        _loading = false;
    }

    private void OnThemeControlChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.IsDarkMode = ChkDarkMode.IsChecked == true;
        UpdatePaletteVisibility();
        _onThemeChanged();
        HighlightSelectedColorButtons();
    }

    private void BtnLightColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag && Enum.TryParse<AppColorTheme>(tag, out var theme))
        {
            _settings.ColorTheme = theme;
            _onThemeChanged();
            HighlightSelectedColorButtons();
        }
    }

    private void BtnDarkColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag && Enum.TryParse<DarkAppColorTheme>(tag, out var theme))
        {
            _settings.DarkColorTheme = theme;
            _onThemeChanged();
            HighlightSelectedColorButtons();
        }
    }

    private void UpdatePaletteVisibility()
    {
        LightPalettePanel.Visibility = _settings.IsDarkMode ? Visibility.Collapsed : Visibility.Visible;
        DarkPalettePanel.Visibility = _settings.IsDarkMode ? Visibility.Visible : Visibility.Collapsed;
    }

    private void HighlightSelectedColorButtons()
    {
        var res = Application.Current.Resources;
        var accent = (Brush)res["AccentBrush"];
        var accentSoft = (Brush)res["AccentSoftBrush"];
        var surfaceAlt = (Brush)res["SurfaceAltBrush"];
        var border = (Brush)res["BorderBrush"];

        Button[] lightButtons = { BtnThemeOcean, BtnThemeEmerald, BtnThemeViolet, BtnThemeAmber, BtnThemeCrimson };
        foreach (var btn in lightButtons)
        {
            bool selected = string.Equals(btn.Tag?.ToString(), _settings.ColorTheme.ToString(), StringComparison.Ordinal);
            btn.BorderBrush = selected ? accent : border;
            btn.Background = selected ? accentSoft : surfaceAlt;
        }

        Button[] darkButtons = { BtnDarkWhite, BtnDarkCyan, BtnDarkMint, BtnDarkViolet, BtnDarkGold, BtnDarkRose };
        foreach (var btn in darkButtons)
        {
            bool selected = string.Equals(btn.Tag?.ToString(), _settings.DarkColorTheme.ToString(), StringComparison.Ordinal);
            btn.BorderBrush = selected ? accent : border;
            btn.Background = selected ? accentSoft : surfaceAlt;
        }
    }

    private void OnAnyChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        var oldMode = _settings.Mode;
        var oldProto = _settings.AetherProto;
        var oldIp = _settings.IpMode;

        _settings.Mode = (CoreMode)Math.Max(0, CmbCoreMode.SelectedIndex);
        _settings.AetherProto = (AetherProtocol)Math.Max(0, CmbAetherProto.SelectedIndex);
        _settings.ScanMode = ValueAt(ScanModes, CmbScanMode.SelectedIndex, "balanced");
        _settings.IpMode = (IpScanMode)Math.Max(0, CmbIpMode.SelectedIndex);
        _settings.NoizeProfile = ValueAt(NoizeProfiles, CmbNoizeProfile.SelectedIndex, "auto");
        _settings.QuickReconnect = ChkQuickReconnect.IsChecked == true;

        _settings.EnableFirewallNoize = ChkFragment.IsChecked == true;
        _settings.FragmentSize = TxtFragmentSize.Text.Trim();
        _settings.FragmentDelay = TxtFragmentDelay.Text.Trim();
        _settings.DisableQuicV2 = ChkDisableQuicV2.IsChecked == true;
        _settings.NoDataCheck = ChkNoDataCheck.IsChecked == true;

        _settings.PeerOverride = TxtPeer.Text.Trim();
        _settings.H2PeerOverride = TxtH2Peer.Text.Trim();
        _settings.GoolInnerPeer = TxtGoolPeer.Text.Trim();
        _settings.WiwOuterPeer = TxtWiwOuter.Text.Trim();
        _settings.WiwInnerPeer = TxtWiwInner.Text.Trim();
        _settings.MimOuterPeer = TxtMimOuter.Text.Trim();
        _settings.MimInnerPeer = TxtMimInner.Text.Trim();
        _settings.WgKeepaliveSecs = ParsePositiveInt(TxtKeepalive.Text, 5);
        _settings.MasqueStartupSecs = ParsePositiveInt(TxtStartupSecs.Text, 30);
        _settings.ValidateSecs = ParsePositiveInt(TxtValidateSecs.Text, 10);
        _settings.ReconnectSecs = ParsePositiveInt(TxtReconnectSecs.Text, 2);

        _settings.MasqueSni = TxtMasqueSni.Text.Trim();
        _settings.EchMode = ValueAt(EchModes, CmbEchMode.SelectedIndex, "off");
        _settings.EchCustomConfig = TxtEchCustom.Text.Trim();
        _settings.EchDns = TxtEchDns.Text.Trim();
        _settings.EchDomain = TxtEchDomain.Text.Trim();
        _settings.TlsVerify = ChkTlsVerify.IsChecked == true;

        _settings.ApiAddress = TxtApiAddress.Text.Trim();
        _settings.ApiHost = TxtApiHost.Text.Trim();
        _settings.ApiSni = TxtApiSni.Text.Trim();
        _settings.TlsGroups = TxtTlsGroups.Text.Trim();
        _settings.TlsKeyShares = TxtTlsKeyShares.Text.Trim();
        _settings.TlsCiphers = TxtTlsCiphers.Text.Trim();
        _settings.Tls13Ciphers = TxtTls13Ciphers.Text.Trim();
        _settings.TlsSigAlgs = TxtTlsSigAlgs.Text.Trim();
        _settings.TlsCertCompression = TxtTlsCertComp.Text.Trim();
        _settings.TlsAlps = ValueAt(AlpsModes, CmbTlsAlps.SelectedIndex, "");
        _settings.TlsServerPadding = TxtTlsPadding.Text.Trim();
        _settings.DisableGrease = ChkDisableGrease.IsChecked == true;
        _settings.EnableGreaseSigalgs = ChkEnableGreaseSigalgs.IsChecked == true;
        _settings.EnableEchGrease = ChkEnableEchGrease.IsChecked == true;
        _settings.DisableOcspStapling = ChkDisableOcsp.IsChecked == true;
        _settings.DisableSct = ChkDisableSct.IsChecked == true;
        _settings.DisableSessionTicket = ChkDisableSessionTicket.IsChecked == true;
        _settings.DisableExtensionPermutation = ChkDisableExtPerm.IsChecked == true;

        _settings.ExitLocation = TxtExitLoc.Text.Trim();
        _settings.TunnelDns = TxtTunnelDns.Text.Trim();
        _settings.UpstreamProxy = TxtUpstream.Text.Trim();
        _settings.RouteDirect = TxtRouteDirect.Text.Trim();
        _settings.RouteBlock = TxtRouteBlock.Text.Trim();

        _settings.TeamName = TxtTeamName.Text.Trim();
        _settings.AccessToken = TxtAccessToken.Text.Trim();
        _settings.AccessClientId = TxtAccessId.Text.Trim();
        _settings.AccessClientSecret = TxtAccessSecret.Text.Trim();
        _settings.UseTeamGateway = ChkTeamGateway.IsChecked == true;
        _settings.PerfProfile = ValueAt(PerfProfiles, CmbPerfProfile.SelectedIndex, "medium");
        _settings.AetherLogLevel = ValueAt(LogLevels, CmbAetherLogLevel.SelectedIndex, "info");
        _settings.AutoReprovision = ChkAutoReprovision.IsChecked == true;

        _settings.PsiphonRegion = (CmbPsiphonRegion.SelectedItem as CountryOption)?.Code ?? "";
        _settings.PsiphonTransportMode = (PsiphonMode)Math.Max(0, CmbPsiphonMode.SelectedIndex);

        _settings.TorExitCountry = (CmbTorExitCountry.SelectedItem as CountryOption)?.Code ?? "";
        _settings.TorBridgeMode = (TorBridgeType)Math.Max(0, CmbTorBridge.SelectedIndex);
        _settings.TorCustomBridges = TxtTorBridges.Text;

        _settings.EnableDnsLeakGuard = ChkDnsGuard.IsChecked == true;
        _settings.BlockIpv6Traffic = ChkBlockIpv6.IsChecked == true;

        if (oldMode != _settings.Mode || oldProto != _settings.AetherProto || oldIp != _settings.IpMode)
            _orchestrator.ClearGatewayCache(silent: true);

        _settingsDirty = true;
        _saveDebounceTimer.Stop();
        _saveDebounceTimer.Start();
    }

    private void FlushSave()
    {
        _saveDebounceTimer.Stop();
        if (_settingsDirty)
        {
            _settingsDirty = false;
            _onChanged();
        }
    }

    private void RefreshLogs()
    {
        _logsDirty = false;
        TxtLogs.Text = _orchestrator.GetLogsSnapshot();
        TxtLogs.ScrollToEnd();
    }

    private void BtnOpenCores_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(AppPaths.CoresDir);
        Process.Start(new ProcessStartInfo("explorer.exe", AppPaths.CoresDir) { UseShellExecute = true });
    }

    private void BtnClearCache_Click(object sender, RoutedEventArgs e)
    {
        int count = _orchestrator.ClearGatewayCache();
        MessageBox.Show($"Cleared {count} cached gateway file(s).", "Q99", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnCopyLogs_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(_orchestrator.GetLogsSnapshot());
    }

    private static int FindCountryIndex(CountryOption[] list, string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return 0;
        int idx = Array.FindIndex(list, c => string.Equals(c.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
        return idx >= 0 ? idx : 0;
    }

    private static int IndexOfOrDefault(string[] arr, string? val, int fallback)
    {
        if (string.IsNullOrWhiteSpace(val)) return fallback;
        int idx = Array.FindIndex(arr, x => string.Equals(x, val, StringComparison.OrdinalIgnoreCase));
        return idx >= 0 ? idx : fallback;
    }

    private static string ValueAt(string[] arr, int index, string fallback) =>
        index >= 0 && index < arr.Length ? arr[index] : fallback;

    private static int ParsePositiveInt(string? text, int fallback) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0 ? n : fallback;
}
