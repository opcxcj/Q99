using System.Net.Sockets;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Security;

namespace Q99.Services.Cores;

public sealed class TunnelOrchestrator : IDisposable
{
    private readonly ProcessSupervisor _supervisor = new();
    private readonly LeakGuard _leakGuard = new();
    private readonly List<string> _logs = new();
    private readonly object _logLock = new();

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;
    public event Action<ConnectionState>? StateChanged;
    public event Action<string>? LogReceived;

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
        if (State != ConnectionState.Disconnected) return;

        SetState(ConnectionState.Connecting);
        try
        {
            ValidateRequiredBinaries(cfg);

            int targetSocksPort;
            bool isTcpOnly = false;

            switch (cfg.Mode)
            {
                case CoreMode.AetherOnly:
                    AetherRunner.Start(_supervisor, cfg, null, Log);
                    targetSocksPort = cfg.AetherSocksPort;
                    await WaitForPortAsync(targetSocksPort, TimeSpan.FromSeconds(45), ct);
                    break;

                case CoreMode.TorViaAether:
                    AetherRunner.Start(_supervisor, cfg, null, Log);
                    isTcpOnly = true;
                    targetSocksPort = cfg.TorStyle == TorRoutingStyle.WarpThenTor
                        ? cfg.AetherTorSocksPort
                        : cfg.AetherSocksPort;
                    await WaitForPortAsync(targetSocksPort, TimeSpan.FromSeconds(90), ct);
                    break;

                case CoreMode.PsiphonOnly:
                    PsiphonRunner.Start(_supervisor, cfg, Log);
                    targetSocksPort = cfg.PsiphonSocksPort;
                    await WaitForPortAsync(targetSocksPort, TimeSpan.FromSeconds(45), ct);
                    break;

                case CoreMode.ChainedPsiphonFirst:
                    PsiphonRunner.Start(_supervisor, cfg, Log);
                    await WaitForPortAsync(cfg.PsiphonSocksPort, TimeSpan.FromSeconds(45), ct);
                    AetherRunner.Start(_supervisor, cfg, cfg.PsiphonSocksPort, Log);
                    targetSocksPort = cfg.AetherSocksPort;
                    await WaitForPortAsync(targetSocksPort, TimeSpan.FromSeconds(45), ct);
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }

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
        SetState(ConnectionState.Disconnected);
        Log("Disconnected.");
    }

    private static void ValidateRequiredBinaries(Q99Settings cfg)
    {
        EnsureExists("sing-box.exe");
        EnsureExists("wintun.dll");

        if (cfg.Mode is CoreMode.AetherOnly or CoreMode.TorViaAether or CoreMode.ChainedPsiphonFirst)
            EnsureExists("aether.exe");

        if (cfg.Mode is CoreMode.PsiphonOnly or CoreMode.ChainedPsiphonFirst)
            EnsureExists("psiphon-tunnel-core.exe");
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
        string entry = $"{DateTime.Now:HH:mm:ss} {line}";
        lock (_logLock)
        {
            _logs.Add(entry);
            if (_logs.Count > 300) _logs.RemoveAt(0);
        }
        LogReceived?.Invoke(entry);
    }

    public void Dispose()
    {
        Disconnect();
        _supervisor.Dispose();
    }
}
