using System.Windows;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Cores;
using Q99.Services.Telemetry;
using Q99.UI;
using Q99.UI.Themes;

namespace Q99;

public partial class App : Application
{
    private Mutex? _instanceMutex;
    private bool _ownsMutex;

    public TunnelOrchestrator Orchestrator { get; private set; } = null!;
    public StatsMonitor Stats { get; private set; } = null!;

    private void OnStartup(object sender, StartupEventArgs e)
    {
        _instanceMutex = new Mutex(true, "Global\\Q99_SingleInstance_Mutex", out bool createdNew);
        _ownsMutex = createdNew;

        if (!createdNew)
        {
            MessageBox.Show("Q99 is already running.", "Q99", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            try { Stats?.Stop(); } catch { }
            try { Orchestrator?.Disconnect(); } catch { }
            MessageBox.Show($"Unexpected error:\n{args.Exception.Message}", "Q99 Error", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, _) => SafeDispose();

        var settings = SettingsStore.Load();
        ThemeManager.ApplyTheme(settings.IsDarkMode, settings.ColorTheme, settings.DarkColorTheme);

        Orchestrator = new TunnelOrchestrator();
        Stats = new StatsMonitor(
            SingBoxConfigBuilder.TunInterfaceName,
            () => Orchestrator.State == ConnectionState.Connected);

        var mainWindow = new MainWindow(settings, Orchestrator, Stats);
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    private void SafeDispose()
    {
        try { Stats?.Dispose(); } catch { }
        try { Orchestrator?.Dispose(); } catch { }
    }

    private void OnExit(object sender, ExitEventArgs e)
    {
        SafeDispose();

        if (_ownsMutex && _instanceMutex != null)
        {
            try { _instanceMutex.ReleaseMutex(); } catch { }
        }
        _instanceMutex?.Dispose();
        _instanceMutex = null;
    }
}
