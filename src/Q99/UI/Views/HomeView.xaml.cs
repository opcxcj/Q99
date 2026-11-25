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
    private CancellationTokenSource? _connectCts;

    public HomeView(Q99Settings settings, TunnelOrchestrator orchestrator, StatsMonitor stats)
    {
        InitializeComponent();
        _settings = settings;
        _orchestrator = orchestrator;
        _stats = stats;

        _orchestrator.StateChanged += state => Dispatcher.Invoke(() => ApplyState(state));
        _stats.StatsUpdated += s => Dispatcher.Invoke(() => UpdateStats(s));

        Loaded += (_, _) =>
        {
            RefreshProfileTitle();
            ApplyState(_orchestrator.State);
        };
    }

    public void RefreshProfileTitle() => TxtProfileName.Text = _settings.GetActiveProfileTitle();
    public void RefreshVisualState() => ApplyState(_orchestrator.State);

    private async void BtnConnect_Click(object sender, RoutedEventArgs e)
    {
        if (_orchestrator.State == ConnectionState.Disconnected)
        {
            _connectCts = new CancellationTokenSource();
            try
            {
                await _orchestrator.ConnectAsync(_settings, _connectCts.Token);
                _stats.Start();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Q99 Connection Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        else
        {
            _connectCts?.Cancel();
            _stats.Stop();
            _orchestrator.Disconnect();
        }
    }

    private void ApplyState(ConnectionState state)
    {
        var circle = BtnConnect.Template.FindName("CircleBorder", BtnConnect) as Border;
        var label = BtnConnect.Template.FindName("TxtCircleLabel", BtnConnect) as TextBlock;
        if (circle == null || label == null) return;

        var res = Application.Current.Resources;
        switch (state)
        {
            case ConnectionState.Disconnected:
                circle.Background = (Brush)res["CircleOffFillBrush"];
                circle.BorderBrush = (Brush)res["CircleOffBorderBrush"];
                label.Text = "OFF";
                label.Foreground = (Brush)res["TextPrimaryBrush"];
                TxtStatus.Text = "Disconnected";
                break;

            case ConnectionState.Connecting:
                circle.Background = (Brush)res["CircleConnectingFillBrush"];
                circle.BorderBrush = (Brush)res["CircleConnectingBorderBrush"];
                label.Text = "...";
                label.Foreground = (Brush)res["TextPrimaryBrush"];
                TxtStatus.Text = "Connecting...";
                break;

            case ConnectionState.Connected:
                circle.Background = (Brush)res["CircleOnFillBrush"];
                circle.BorderBrush = (Brush)res["CircleOnBorderBrush"];
                label.Text = "ON";
                label.Foreground = (Brush)res["AccentBrush"];
                TxtStatus.Text = "Connected";
                break;
        }
    }

    private void UpdateStats(TrafficStats s)
    {
        TxtDownSpeed.Text = $"↓ {StatsMonitor.FormatSpeed(s.DownloadBytesPerSec)}";
        TxtUpSpeed.Text = $"↑ {StatsMonitor.FormatSpeed(s.UploadBytesPerSec)}";
        TxtTotalData.Text = StatsMonitor.FormatBytes(s.TotalReceivedBytes + s.TotalSentBytes);
        TxtPing.Text = s.PingMs.HasValue ? $"{s.PingMs} ms" : "-- ms";
    }
}
