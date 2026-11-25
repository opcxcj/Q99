using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Cores;

namespace Q99.UI.Views;

public partial class SettingsView : UserControl
{
    private readonly Q99Settings _settings;
    private readonly TunnelOrchestrator _orchestrator;
    private readonly Action _onChanged;
    private bool _loading = true;

    public SettingsView(Q99Settings settings, TunnelOrchestrator orchestrator, Action onChanged)
    {
        InitializeComponent();
        _settings = settings;
        _orchestrator = orchestrator;
        _onChanged = onChanged;

        _orchestrator.LogReceived += _ => Dispatcher.Invoke(RefreshLogs);
        LoadFromSettings();
        RefreshLogs();
    }

    private void LoadFromSettings()
    {
        _loading = true;
        CmbCoreMode.SelectedIndex = (int)_settings.Mode;
        CmbAetherProto.SelectedIndex = (int)_settings.AetherProto;
        CmbScanMode.SelectedIndex = _settings.ScanMode == "turbo" ? 1 : 0;
        ChkNoize.IsChecked = _settings.EnableFirewallNoize;
        ChkForceIPv4.IsChecked = _settings.ForceIPv4Endpoints;
        CmbTorStyle.SelectedIndex = (int)_settings.TorStyle;
        TxtPsiphonRegion.Text = _settings.PsiphonRegion;
        TxtUpstreamFlag.Text = _settings.AetherUpstreamFlag;
        ChkDnsGuard.IsChecked = _settings.EnableDnsLeakGuard;
        ChkBlockIpv6.IsChecked = _settings.BlockIpv6Traffic;
        UpdateSectionVisibility();
        _loading = false;
    }

    private void OnAnyChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _settings.Mode = (CoreMode)Math.Max(0, CmbCoreMode.SelectedIndex);
        _settings.AetherProto = (AetherProtocol)Math.Max(0, CmbAetherProto.SelectedIndex);
        _settings.ScanMode = CmbScanMode.SelectedIndex == 1 ? "turbo" : "balanced";
        _settings.EnableFirewallNoize = ChkNoize.IsChecked == true;
        _settings.ForceIPv4Endpoints = ChkForceIPv4.IsChecked == true;
        _settings.TorStyle = (TorRoutingStyle)Math.Max(0, CmbTorStyle.SelectedIndex);
        _settings.PsiphonRegion = TxtPsiphonRegion.Text.Trim();
        _settings.AetherUpstreamFlag = TxtUpstreamFlag.Text.Trim();
        _settings.EnableDnsLeakGuard = ChkDnsGuard.IsChecked == true;
        _settings.BlockIpv6Traffic = ChkBlockIpv6.IsChecked == true;

        UpdateSectionVisibility();
        _onChanged();
    }

    private void UpdateSectionVisibility()
    {
        var mode = (CoreMode)Math.Max(0, CmbCoreMode.SelectedIndex);
        PanelAether.Visibility = mode is CoreMode.AetherOnly or CoreMode.TorViaAether or CoreMode.ChainedPsiphonFirst
            ? Visibility.Visible : Visibility.Collapsed;
        PanelTor.Visibility = mode == CoreMode.TorViaAether ? Visibility.Visible : Visibility.Collapsed;
        PanelPsiphon.Visibility = mode is CoreMode.PsiphonOnly or CoreMode.ChainedPsiphonFirst
            ? Visibility.Visible : Visibility.Collapsed;
        PanelChained.Visibility = mode == CoreMode.ChainedPsiphonFirst ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshLogs()
    {
        TxtLogs.Text = _orchestrator.GetLogsSnapshot();
        TxtLogs.ScrollToEnd();
    }

    private void BtnOpenCores_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(AppPaths.CoresDir);
        Process.Start(new ProcessStartInfo("explorer.exe", AppPaths.CoresDir) { UseShellExecute = true });
    }

    private void BtnCopyLogs_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(_orchestrator.GetLogsSnapshot());
    }
}
