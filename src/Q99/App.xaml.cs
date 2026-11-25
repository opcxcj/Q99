using System.Windows;
using Q99.Services.Config;
using Q99.Services.Cores;
using Q99.Services.Telemetry;
using Q99.UI;
using Q99.UI.Themes;

namespace Q99;

public partial class App : Application
{
    private Mutex? _instanceMutex;
    public TunnelOrchestrator Orchestrator { get; private set; } = null!;
    public StatsMonitor Stats { get; private set; } = null!;

    private void OnStartup(object sender, StartupEventArgs e)
    {
        _instanceMutex = new Mutex(true, "Global\\Q99_SingleInstance_Mutex", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("Q99 is already running.", "Q99", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        var settings = SettingsStore.Load();
        ThemeManager.ApplyTheme(settings.IsDarkMode);

        Orchestrator = new TunnelOrchestrator();
        Stats = new StatsMonitor(SingBoxConfigBuilder.TunInterfaceName);

        var mainWindow = new MainWindow(settings, Orchestrator, Stats);
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    private void OnExit(object sender, ExitEventArgs e)
    {
        Stats?.Dispose();
        Orchestrator?.Dispose();
        _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();
    }
}
