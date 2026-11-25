using System.IO;
using System.Net.Sockets;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Security;

namespace Q99.Services.Cores;

public sealed class TunnelOrchestrator : IDisposable
{
    private const int MaxLogLines = 200;

    private readonly ProcessSupervisor _supervisor = new();
    private readonly LeakGuard _leakGuard = new();
    private readonly Queue<string> _logs = new(MaxLogLines + 1);
    private readonly object _logLock = new();
    private bool _disposed;

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;
    public event Action<ConnectionState>? StateChanged;
    public event Action? LogsUpdated;

    public TunnelOrchestrator()
    {
        _leakGuard.CleanupStaleRules();
    }

    public string GetLogsSnapshot()
    {
        lock (_logLock)
            return string.Join(Environment.NewLine, _logs);
    }

    public async Task ConnectAsync(Q99Settings cfg, CancellationToken ct)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (State != ConnectionState.Disconnected) return;

        SetState(ConnectionState.Connecting);
        try
        {
            ValidateRequiredBinaries(cfg);

            int targetSocksPort = AetherRunner.Start(_supervisor, cfg, Log);

            // حالت‌هایی که خروجی نهایی‌شان TCP-only است (مثل Tor از طریق WARP یا Tor Only)
            bool isTcpOnly = cfg.Mode == CoreMode.TorViaAether &&
                             cfg.TorStyle != TorRoutingStyle.TorThenWarp;

            var timeout = cfg.Mode == CoreMode.TorViaAether
                ? TimeSpan.FromSeconds(90)
                : TimeSpan.FromSeconds(Math.Max(45, cfg.MasqueStartupSecs + 20));

            await WaitForPortAsync(targetSocksPort, timeout, ct);

            if (cfg.EnableDnsLeakGuard)
            {
                Log("Applying DNS leak firewall guard...");
                _leakGuard.EnableDnsLeakBlock(SingBoxConfigBuilder.TunInterfaceName);
            }

            string sbPath = Path.Combine(AppPaths.RuntimeDir, "sing-box.json");
            string sbJson = SingBoxConfigBuilder.BuildJson(cfg, targetSocksPort, isTcpOnly);
            await File.WriteAllTextAsync(sbPath, sbJson, ct);

            Log("Starting sing-box TUN...");
            _supervisor.StartManaged(
                Path.Combine(AppPaths.CoresDir, "sing-box.exe"),
                new[] { "run", "-c", sbPath },
                AppPaths.CoresDir,
                m => Log($"[sing-box] {m}"));

            SetState(ConnectionState.Connected);
            Log("Q99 tunnel is active.");
        }
        catch
        {
            Disconnect();
            throw;
        }
    }

    public void Disconnect()
    {
        _supervisor.StopAll();
        _leakGuard.CleanupStaleRules();
        CleanupRuntimeArtifacts();

        if (State != ConnectionState.Disconnected)
        {
            SetState(ConnectionState.Disconnected);
            Log("Disconnected.");
        }
    }

    public int ClearGatewayCache()
    {
        int removed = 0;
        if (!Directory.Exists(AppPaths.AetherDir)) return 0;

        foreach (var file in Directory.GetFiles(AppPaths.AetherDir, "*-lastconn.toml"))
        {
            try
            {
                File.Delete(file);
                removed++;
            }
            catch { }
        }
        Log($"Cleared {removed} cached gateway file(s).");
        return removed;
    }

    private static void CleanupRuntimeArtifacts()
    {
        try
        {
            string sbPath = Path.Combine(AppPaths.RuntimeDir, "sing-box.json");
            if (File.Exists(sbPath)) File.Delete(sbPath);
        }
        catch { }
    }

    private static void ValidateRequiredBinaries(Q99Settings cfg)
    {
        EnsureExists("aether.exe");
        EnsureExists("sing-box.exe");
        EnsureExists("wintun.dll");

        if (cfg.Mode is CoreMode.PsiphonOnly or CoreMode.ChainedPsiphonFirst or CoreMode.ChainedAetherFirst)
        {
            string direct = Path.Combine(AppPaths.CoresDir, "psiphon-tunnel-core.exe");
            string pt = Path.Combine(AppPaths.CoresDir, "pt", "psiphon-tunnel-core.exe");
            if (!File.Exists(direct) && !File.Exists(pt))
            {
                throw new FileNotFoundException(
                    "Required file missing in bin-cores/ or bin-cores/pt/: psiphon-tunnel-core.exe",
                    direct);
            }
        }
    }

    private static void EnsureExists(string file)
    {
        string full = Path.Combine(AppPaths.CoresDir, file);
        if (!File.Exists(full))
            throw new FileNotFoundException($"Required file missing in bin-cores/: {file}", full);
    }

    private static async Task WaitForPortAsync(int port, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var tcp = new TcpClient();
                await tcp.ConnectAsync("127.0.0.1", port, ct);
                return;
            }
            catch (SocketException)
            {
                await Task.Delay(350, ct);
            }
        }
        throw new TimeoutException($"Core did not open port 127.0.0.1:{port} in time.");
    }

    private void SetState(ConnectionState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }

    private void Log(string line)
    {
        if (_disposed) return;

        string entry = $"{DateTime.Now:HH:mm:ss} {line}";
        lock (_logLock)
        {
            if (_logs.Count >= MaxLogLines)
                _logs.Dequeue();
            _logs.Enqueue(entry);
        }
        LogsUpdated?.Invoke();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Disconnect();
        _supervisor.Dispose();
    }
}
