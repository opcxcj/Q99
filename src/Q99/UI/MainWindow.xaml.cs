using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Cores;
using Q99.Services.Telemetry;
using Q99.UI.Services;
using Q99.UI.Themes;
using Q99.UI.Views;

namespace Q99.UI;

public partial class MainWindow : Window
{
    private readonly Q99Settings _settings;
    private readonly TunnelOrchestrator _orchestrator;
    private readonly StatsMonitor _stats;
    private readonly HomeView _homeView;
    private readonly SettingsView _settingsView;
    private readonly TrayIconService _tray;
    private bool _allowClose;

    public MainWindow(Q99Settings settings, TunnelOrchestrator orchestrator, StatsMonitor stats)
    {
        InitializeComponent();
        _settings = settings;
        _orchestrator = orchestrator;
        _stats = stats;

        TryLoadWindowIcon();

        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver != null)
            TxtVersion.Text = $"v{ver.Major}.{ver.Minor}.{ver.Build}";

        _homeView = new HomeView(_settings, orchestrator, stats, OpenSettingsLogs);
        _settingsView = new SettingsView(_settings, orchestrator, OnSettingsChanged, OnThemeSettingsChanged);

        _tray = new TrayIconService(
            this,
            ToggleWindowVisibility,
            () => _homeView.ToggleConnectionFromTray(),
            ExitApplication,
            GetCurrentConnectedColor());

        _orchestrator.StateChanged += state =>
        {
            if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
            Dispatcher.BeginInvoke(() => _tray.UpdateState(state, _settings.GetActiveProfileTitle()));
        };

        IsVisibleChanged += (_, _) => UpdateStatsVisibility();
        StateChanged += (_, _) => UpdateStatsVisibility();
        Application.Current.SessionEnding += (_, _) => _allowClose = true;

        UpdateThemePill();
        SelectTab(isHome: true);
    }

    private void UpdateStatsVisibility()
    {
        bool visible = IsVisible && WindowState != WindowState.Minimized;
        _stats.SetUiVisible(visible);
        if (visible && MainContent.Content == _homeView)
            _homeView.RefreshVisualState();
    }

    private static Color GetCurrentConnectedColor() =>
        ((SolidColorBrush)Application.Current.Resources["ConnectedProgressBrush"]).Color;

    private void TryLoadWindowIcon()
    {
        try
        {
            var streamInfo = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/q99.ico"));
            if (streamInfo?.Stream != null)
                Icon = BitmapFrame.Create(streamInfo.Stream);
        }
        catch { }
    }

    private void ToggleWindowVisibility()
    {
        if (IsVisible)
        {
            Hide();
        }
        else
        {
            Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
        }
    }

    private void ExitApplication()
    {
        _allowClose = true;
        _settingsView.FlushPendingSave();
        _homeView.Cleanup();
        _tray.Dispose();
        Close();
        Application.Current.Shutdown();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _settingsView.FlushPendingSave();
        _homeView.Cleanup();
        _tray.Dispose();
        base.OnClosing(e);
    }

    private void OpenSettingsLogs()
    {
        SelectTab(isHome: false);
        _settingsView.ScrollToLogs();
    }

    private void OnSettingsChanged()
    {
        SettingsStore.Save(_settings);
        _homeView.RefreshProfileTitle();
        _tray.UpdateState(_orchestrator.State, _settings.GetActiveProfileTitle());
    }

    private void OnThemeSettingsChanged()
    {
        ThemeManager.ApplyTheme(_settings.IsDarkMode, _settings.ColorTheme, _settings.DarkColorTheme);
        SettingsStore.Save(_settings);
        UpdateThemePill();
        _homeView.RefreshVisualState();
        _tray.UpdateConnectedColor(GetCurrentConnectedColor());
        SelectTab(MainContent.Content == _homeView);
    }

    private void BtnThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        _settings.IsDarkMode = !_settings.IsDarkMode;
        _settingsView.SyncThemeSelection();
        OnThemeSettingsChanged();
    }

    private void UpdateThemePill()
    {
        TxtThemeIcon.Text = _settings.IsDarkMode ? "☀" : "☾";
        TxtThemeLabel.Text = _settings.IsDarkMode ? "Light" : "Dark";
    }

    private void BtnTabHome_Click(object sender, RoutedEventArgs e) => SelectTab(isHome: true);
    private void BtnTabSettings_Click(object sender, RoutedEventArgs e) => SelectTab(isHome: false);

    private void SelectTab(bool isHome)
    {
        MainContent.Content = isHome ? _homeView : _settingsView;
        if (isHome) _homeView.RefreshProfileTitle();

        var res = Application.Current.Resources;
        var accent = (Brush)res["AccentBrush"];
        var accentSoft = (Brush)res["AccentSoftBrush"];
        var muted = (Brush)res["TextSecondaryBrush"];

        if (BtnTabHome.Template.FindName("TabBg", BtnTabHome) is Border bgHome &&
            BtnTabHome.Template.FindName("TxtTabHome", BtnTabHome) is TextBlock tHome &&
            BtnTabSettings.Template.FindName("TabBg", BtnTabSettings) is Border bgSet &&
            BtnTabSettings.Template.FindName("TxtTabSettings", BtnTabSettings) is TextBlock tSet)
        {
            bgHome.Background = isHome ? accentSoft : Brushes.Transparent;
            tHome.Foreground = isHome ? accent : muted;
            tHome.FontWeight = isHome ? FontWeights.SemiBold : FontWeights.Medium;

            bgSet.Background = isHome ? Brushes.Transparent : accentSoft;
            tSet.Foreground = isHome ? muted : accent;
            tSet.FontWeight = isHome ? FontWeights.Medium : FontWeights.SemiBold;
        }
    }
}
