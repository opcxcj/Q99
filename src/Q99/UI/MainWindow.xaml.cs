using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Cores;
using Q99.Services.Telemetry;
using Q99.UI.Themes;
using Q99.UI.Views;

namespace Q99.UI;

public partial class MainWindow : Window
{
    private readonly Q99Settings _settings;
    private readonly HomeView _homeView;
    private readonly SettingsView _settingsView;

    public MainWindow(Q99Settings settings, TunnelOrchestrator orchestrator, StatsMonitor stats)
    {
        InitializeComponent();
        _settings = settings;

        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver != null)
            TxtVersion.Text = $"v{ver.Major}.{ver.Minor}.{ver.Build}";

        _homeView = new HomeView(_settings, orchestrator, stats, OpenSettingsLogs);
        _settingsView = new SettingsView(_settings, orchestrator, OnSettingsChanged);

        UpdateThemePill();
        SelectTab(isHome: true);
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
    }

    private void BtnThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        _settings.IsDarkMode = !_settings.IsDarkMode;
        ThemeManager.ApplyTheme(_settings.IsDarkMode);
        SettingsStore.Save(_settings);
        UpdateThemePill();
        _homeView.RefreshVisualState();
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
