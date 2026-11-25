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

        _homeView = new HomeView(_settings, orchestrator, stats);
        _settingsView = new SettingsView(_settings, orchestrator, OnSettingsChanged);

        UpdateThemePill();
        SelectTab(isHome: true);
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
        if (BtnThemeToggle.Template.FindName("TxtThemeIcon", BtnThemeToggle) is TextBlock icon &&
            BtnThemeToggle.Template.FindName("TxtThemeLabel", BtnThemeToggle) is TextBlock label)
        {
            icon.Text = _settings.IsDarkMode ? "☀" : "☾";
            label.Text = _settings.IsDarkMode ? "Light Mode" : "Dark Mode";
        }
    }

    private void BtnTabHome_Click(object sender, RoutedEventArgs e) => SelectTab(isHome: true);
    private void BtnTabSettings_Click(object sender, RoutedEventArgs e) => SelectTab(isHome: false);

    private void SelectTab(bool isHome)
    {
        MainContent.Content = isHome ? _homeView : _settingsView;

        var accent = (Brush)Application.Current.Resources["AccentBrush"];
        var muted = (Brush)Application.Current.Resources["TextSecondaryBrush"];

        if (BtnTabHome.Template.FindName("TxtTabHome", BtnTabHome) is TextBlock tHome &&
            BtnTabSettings.Template.FindName("TxtTabSettings", BtnTabSettings) is TextBlock tSettings)
        {
            tHome.Foreground = isHome ? accent : muted;
            tHome.FontWeight = isHome ? FontWeights.SemiBold : FontWeights.Normal;
            tSettings.Foreground = isHome ? muted : accent;
            tSettings.FontWeight = isHome ? FontWeights.Normal : FontWeights.SemiBold;
        }
    }
}
