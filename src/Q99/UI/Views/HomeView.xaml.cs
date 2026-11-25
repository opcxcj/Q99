using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Q99.Models;
using Q99.Services.Cores;
using Q99.Services.Telemetry;

namespace Q99.UI.Views;

public partial class HomeView : UserControl
{
    private readonly Q99Settings _settings;
    private readonly TunnelOrchestrator _orchestrator;
    private readonly StatsMonitor _stats;
    private readonly Action _openSettingsLogs;
    private CancellationTokenSource? _connectCts;
    private int _currentPercent;

    public HomeView(Q99Settings settings, TunnelOrchestrator orchestrator, StatsMonitor stats, Action openSettingsLogs)
    {
        InitializeComponent();
        _settings = settings;
        _orchestrator = orchestrator;
        _stats = stats;
        _openSettingsLogs = openSettingsLogs;

        _orchestrator.StateChanged += OnStateChanged;
        _orchestrator.ProgressChanged += OnProgressChanged;
        _stats.StatsUpdated += OnStatsUpdated;
        _stats.ExitAddressUpdated += OnExitAddressUpdated;

        Loaded += (_, _) =>
        {
            RefreshProfileTitle();
            ApplyState(_orchestrator.State);
        };
    }

    public void ToggleConnectionFromTray() => BtnConnect_Click(this, new RoutedEventArgs());

    private void OnStateChanged(ConnectionState state)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        Dispatcher.BeginInvoke(() => ApplyState(state));
    }

    private void OnProgressChanged(ConnectionProgress progress)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        Dispatcher.BeginInvoke(() =>
        {
            _currentPercent = progress.Percent;
            PrgConnect.Value = progress.Percent;
            TxtStage.Text = progress.Stage;
            UpdateProgressArc(progress.Percent);
        });
    }

    private void OnStatsUpdated(TrafficStats stats)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        Dispatcher.BeginInvoke(() => UpdateStats(stats));
    }

    private void OnExitAddressUpdated(string? exitText)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        Dispatcher.BeginInvoke(() =>
        {
            if (string.IsNullOrWhiteSpace(exitText) || _orchestrator.State != ConnectionState.Connected)
            {
                ExitIpBadge.Visibility = Visibility.Collapsed;
                TxtExitIp.Text = "";
            }
            else
            {
                TxtExitIp.Text = exitText;
                ExitIpBadge.Visibility = Visibility.Visible;
            }
        });
    }

    public void RefreshProfileTitle()
    {
        TxtProfileName.Text = _settings.GetActiveProfileTitle();
        TxtTunBadge.Text = $"TUN: {_orchestrator.ActiveTunInterfaceName}";
        TxtGuardBadge.Text = _settings.EnableDnsLeakGuard ? "Guard: ON" : "Guard: OFF";
    }

    public void RefreshVisualState() => ApplyState(_orchestrator.State);

    private async void BtnConnect_Click(object sender, RoutedEventArgs e)
    {
        if (_orchestrator.State == ConnectionState.Disconnected)
        {
            ErrorBanner.Visibility = Visibility.Collapsed;
            DisposeConnectCts();
            _connectCts = new CancellationTokenSource();
            try
            {
                await _orchestrator.ConnectAsync(_settings, _connectCts.Token);
                TxtTunBadge.Text = $"TUN: {_orchestrator.ActiveTunInterfaceName}";
                _stats.Start(_orchestrator.ActiveTunInterfaceName);
            }
            catch (OperationCanceledException)
            {
                TxtStage.Text = "Connection cancelled.";
            }
            catch (Exception ex)
            {
                TxtErrorMessage.Text = ex.Message;
                ErrorBanner.Visibility = Visibility.Visible;
                TxtStage.Text = "Failed to connect";
                UpdateProgressArc(0);
                PrgConnect.Value = 0;
            }
        }
        else
        {
            try { _connectCts?.Cancel(); } catch { }
            DisposeConnectCts();
            _stats.Stop();
            _orchestrator.Disconnect();
        }
    }

    private void BtnViewLogs_Click(object sender, RoutedEventArgs e) => _openSettingsLogs();
    private void BtnDismissError_Click(object sender, RoutedEventArgs e) => ErrorBanner.Visibility = Visibility.Collapsed;

    private void DisposeConnectCts()
    {
        var old = _connectCts;
        _connectCts = null;
        old?.Dispose();
    }

    private void ApplyState(ConnectionState state)
    {
        var circle = BtnConnect.Template.FindName("CircleBorder", BtnConnect) as Border;
        var label = BtnConnect.Template.FindName("TxtCircleLabel", BtnConnect) as TextBlock;
        var sub = BtnConnect.Template.FindName("TxtCircleSub", BtnConnect) as TextBlock;
        if (circle == null || label == null || sub == null) return;

        var res = Application.Current.Resources;
        switch (state)
        {
            case ConnectionState.Disconnected:
                circle.Background = (Brush)res["SurfaceBrush"];
                circle.BorderBrush = (Brush)res["BorderBrush"];
                label.Text = "CONNECT";
                label.Foreground = (Brush)res["TextPrimaryBrush"];
                sub.Text = "Tap to start";
                sub.Foreground = (Brush)res["TextSecondaryBrush"];
                ProgressArc.Stroke = (Brush)res["AccentBrush"];
                PrgConnect.Foreground = (Brush)res["AccentBrush"];
                TxtTunBadge.Text = $"TUN: {SingBoxConfigBuilder.TunInterfaceName}";
                ExitIpBadge.Visibility = Visibility.Collapsed;
                _currentPercent = 0;
                PrgConnect.Value = 0;
                UpdateProgressArc(0);
                if (ErrorBanner.Visibility != Visibility.Visible)
                    TxtStage.Text = "Ready";
                break;

            case ConnectionState.Connecting:
                circle.Background = (Brush)res["WarningSoftBrush"];
                circle.BorderBrush = (Brush)res["WarningBrush"];
                label.Text = "CANCEL";
                label.Foreground = (Brush)res["WarningBrush"];
                sub.Text = "Connecting...";
                sub.Foreground = (Brush)res["TextSecondaryBrush"];
                ProgressArc.Stroke = (Brush)res["WarningBrush"];
                PrgConnect.Foreground = (Brush)res["WarningBrush"];
                ExitIpBadge.Visibility = Visibility.Collapsed;
                UpdateProgressArc(_currentPercent);
                break;

            case ConnectionState.Connected:
                circle.Background = (Brush)res["ConnectedButtonBgBrush"];
                circle.BorderBrush = (Brush)res["ConnectedProgressBrush"];
                label.Text = "ON";
                label.Foreground = (Brush)res["ConnectedButtonFgBrush"];
                sub.Text = "Tap to disconnect";
                sub.Foreground = (Brush)res["ConnectedButtonSubFgBrush"];
                ProgressArc.Stroke = (Brush)res["ConnectedProgressBrush"];
                PrgConnect.Foreground = (Brush)res["ConnectedProgressBrush"];
                _currentPercent = 100;
                PrgConnect.Value = 100;
                UpdateProgressArc(100);
                TxtStage.Text = "Verified & Protected";
                break;
        }
    }

    private void UpdateProgressArc(double percent)
    {
        if (percent <= 0)
        {
            ProgressArc.Data = Geometry.Empty;
            return;
        }

        const double cx = 92.0;
        const double cy = 92.0;
        const double radius = 90.0;

        if (percent >= 100)
        {
            ProgressArc.Data = new EllipseGeometry(new Point(cx, cy), radius, radius);
            return;
        }

        double angle = Math.Clamp(percent, 0, 99.9) * 3.6;
        double rad = (angle - 90.0) * Math.PI / 180.0;
        double endX = cx + radius * Math.Cos(rad);
        double endY = cy + radius * Math.Sin(rad);
        bool isLargeArc = angle > 180.0;

        var fig = new PathFigure
        {
            StartPoint = new Point(cx, cy - radius),
            IsClosed = false
        };
        fig.Segments.Add(new ArcSegment(
            new Point(endX, endY),
            new Size(radius, radius),
            0,
            isLargeArc,
            SweepDirection.Clockwise,
            true));

        var geo = new PathGeometry();
        geo.Figures.Add(fig);
        geo.Freeze();
        ProgressArc.Data = geo;
    }

    private void UpdateStats(TrafficStats s)
    {
        TxtDownSpeed.Text = $"↓ {StatsMonitor.FormatSpeed(s.DownloadBytesPerSec)}";
        TxtUpSpeed.Text = $"↑ {StatsMonitor.FormatSpeed(s.UploadBytesPerSec)}";
        TxtTotalData.Text = StatsMonitor.FormatBytes(s.TotalReceivedBytes + s.TotalSentBytes);
        TxtPing.Text = s.PingMs.HasValue ? $"{s.PingMs} ms" : "-- ms";
    }
}
