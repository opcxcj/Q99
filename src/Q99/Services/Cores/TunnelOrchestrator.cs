using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Q99.Models;
using Q99.Services.Config;
using Q99.Services.Security;

namespace Q99.Services.Cores;

public sealed record ConnectionProgress(int Percent, string Stage);

public sealed partial class TunnelOrchestrator : IDisposable
{
    private const int MaxLogLines = 200;

    private readonly ProcessSupervisor _supervisor = new();
    private readonly LeakGuard _leakGuard = new();
    private readonly Queue<string> _logs = new(MaxLogLines + 1);
    private readonly Queue<string> _recentErrors = new(8);
    private readonly object _logLock = new();

    private CancellationTokenSource? _watchdogCts;
    private Q99Settings? _activeCfg;
    private Process? _activeAether;
    private Process? _activeSingBox;
    private string? _liveTorHint;
    private bool _networkHooked;
    private volatile bool _userStopping;
    private bool _disposed;

    public string ActiveTunInterfaceName { get; private set; } = SingBoxConfigBuilder.TunInterfaceName;
    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;
    public event Action<ConnectionState>? StateChanged;
    public event Action<ConnectionProgress>? ProgressChanged;
    public event Action<string>? ConnectionLost;
    public event Action? LogsUpdated;

    public TunnelOrchestrator()
    {
        _leakGuard.CleanupStaleRules();
        WintunCleanup.RemoveStaleQ99Adapters();
        EnsureCacheClean(logAlways: false);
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

        _userStopping = false;
        _activeCfg = cfg;
        _liveTorHint = null;
        ActiveTunInterfaceName = SingBoxConfigBuilder.TunInterfaceName;
        lock (_logLock) _recentErrors.Clear();

        SetState(ConnectionState.Connecting);
        await ConnectInternalAsync(cfg, ct);
    }

    private async Task ConnectInternalAsync(Q99Settings cfg, CancellationToken ct)
    {
        ReportProgress(8, "Checking cache & core binaries...");

        try
        {
            ValidateRequiredBinaries(cfg);
            EnsureCacheClean(logAlways: true);

            var (aetherProc, targetSocksPort) = await StartAndVerifyCoreAsync(cfg, ct);
            _activeAether = aetherProc;

            bool isTcpOnly = cfg.Mode == CoreMode.TorViaAether &&
                             cfg.TorStyle != TorRoutingStyle.TorThenWarp;

            if (cfg.EnableDnsLeakGuard)
            {
                ReportProgress(84, "Applying DNS leak firewall guard...");
                Log("Applying DNS leak firewall guard...");
                _leakGuard.EnableDnsLeakBlock(SingBoxConfigBuilder.TunInterfaceName);
                HookNetworkChange(true);
            }

            ReportProgress(88, "Preparing TUN adapter...");
            WintunCleanup.RemoveStaleQ99Adapters(Log);

            var (tunName, sbProc) = await StartSingBoxWithTunFallbackAsync(
                cfg, aetherProc, targetSocksPort, isTcpOnly, ct);

            ActiveTunInterfaceName = tunName;
            _activeSingBox = sbProc;

            ReportProgress(100, "Connected");
            SetState(ConnectionState.Connected);
            Log($"Q99 tunnel verified and active ({ActiveTunInterfaceName}).");

            StartWatchdog();
        }
        catch
        {
            Disconnect();
            throw;
        }
    }

    private async Task<(Process AetherProc, int TargetSocksPort)> StartAndVerifyCoreAsync(
        Q99Settings cfg, CancellationToken ct)
    {
        // حالت Psiphon Only: اگر در مود Auto وصل نشد، خودکار با مود CDN (Meek) تلاش می‌کند
        if (cfg.Mode == CoreMode.PsiphonOnly)
        {
            var firstTimeout = cfg.PsiphonTransportMode == PsiphonMode.Auto
                ? TimeSpan.FromSeconds(38)
                : TimeSpan.FromSeconds(75);

            try
            {
                return await LaunchAndProbeOnceAsync(cfg, firstTimeout, null, null, null, ct);
            }
            catch (Exception ex) when (cfg.PsiphonTransportMode == PsiphonMode.Auto && !ct.IsCancellationRequested && !_userStopping)
            {
                Log($"Psiphon Auto failed ({ex.Message}). Switching to CDN fronting (--psiphon-mode cdn)...");
                _supervisor.StopAll();
                await Task.Delay(500, ct);
                ReportProgress(30, "Retrying Psiphon via CDN fronting...");
                return await LaunchAndProbeOnceAsync(cfg, TimeSpan.FromSeconds(65), PsiphonMode.Cdn, null, null, ct);
            }
        }

        // حالت Tor: زمان طولانی‌تر برای بوست‌استرپ و در صورت گیر کردن، تلاش مجدد با پل‌ها/رله‌ها
        if (cfg.Mode == CoreMode.TorViaAether)
        {
            bool canRetryWithBridges = cfg.TorBridgesMode != TorBridgeMode.NoBridges &&
                                       (cfg.TorBridgesMode == TorBridgeMode.Auto || !cfg.TorUseRelays);

            var firstTimeout = canRetryWithBridges
                ? TimeSpan.FromSeconds(95)
                : TimeSpan.FromSeconds(160);

            try
            {
                return await LaunchAndProbeOnceAsync(cfg, firstTimeout, null, null, null, ct);
            }
            catch (Exception ex) when (canRetryWithBridges && !ct.IsCancellationRequested && !_userStopping)
            {
                bool useRelays = cfg.TorStyle == TorRoutingStyle.WarpThenTor;
                Log($"Tor attempt 1 stalled ({ex.Message}). Retrying with forced bridges{(useRelays ? " + relays" : "")}...");
                _supervisor.StopAll();
                _liveTorHint = null;
                await Task.Delay(600, ct);
                ReportProgress(32, useRelays ? "Retrying Tor with bridges & relays..." : "Retrying Tor with forced bridges...");
                return await LaunchAndProbeOnceAsync(
                    cfg,
                    TimeSpan.FromSeconds(110),
                    null,
                    TorBridgeMode.ForceBridges,
                    useRelays ? true : null,
                    ct);
            }
        }

        var defaultTimeout = cfg.Mode is CoreMode.ChainedPsiphonFirst or CoreMode.ChainedAetherFirst
            ? TimeSpan.FromSeconds(75)
            : TimeSpan.FromSeconds(Math.Max(50, cfg.MasqueStartupSecs + 25));

        return await LaunchAndProbeOnceAsync(cfg, defaultTimeout, null, null, null, ct);
    }

    private async Task<(Process AetherProc, int TargetSocksPort)> LaunchAndProbeOnceAsync(
        Q99Settings cfg,
        TimeSpan handshakeTimeout,
        PsiphonMode? psiphonModeOverride,
        TorBridgeMode? torBridgeOverride,
        bool? torRelaysOverride,
        CancellationToken ct)
    {
        _liveTorHint = null;
        ReportProgress(25, $"Starting {cfg.GetActiveProfileTitle()}...");
        var (aetherProc, targetSocksPort) = AetherRunner.Start(
            _supervisor, cfg, OnCoreOutput, psiphonModeOverride, torBridgeOverride, torRelaysOverride);

        ReportProgress(40, "Waiting for local SOCKS5 listener...");
        await WaitForPortAsync(aetherProc, targetSocksPort, TimeSpan.FromSeconds(25), ct);

        ReportProgress(55, "Verifying real tunnel connectivity...");
        await VerifySocksConnectivityAsync(aetherProc, targetSocksPort, handshakeTimeout, ct);

        return (aetherProc, targetSocksPort);
    }

    private async Task<(string TunName, Process SingBoxProc)> StartSingBoxWithTunFallbackAsync(
        Q99Settings cfg,
        Process aetherProc,
        int targetSocksPort,
        bool isTcpOnly,
        CancellationToken ct)
    {
        string[] candidates =
        {
            SingBoxConfigBuilder.TunInterfaceName,
            $"{SingBoxConfigBuilder.TunInterfaceName}2",
            $"{SingBoxConfigBuilder.TunInterfaceName}_{Environment.TickCount64 % 900 + 100}"
        };

        Exception? lastEx = null;
        string sbPath = Path.Combine(AppPaths.RuntimeDir, "sing-box.json");

        for (int i = 0; i < candidates.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            string iface = candidates[i];

            ReportProgress(90 + i * 2, i == 0
                ? "Starting sing-box TUN interface..."
                : $"Retrying TUN with '{iface}'...");

            string sbJson = SingBoxConfigBuilder.BuildJson(cfg, targetSocksPort, isTcpOnly, iface);
            await File.WriteAllTextAsync(sbPath, sbJson, ct);

            var sbProc = _supervisor.StartManaged(
                Path.Combine(AppPaths.CoresDir, "sing-box.exe"),
                new[] { "run", "-c", sbPath },
                AppPaths.CoresDir,
                m => Log($"[sing-box] {m}"));

            try
            {
                string actualName = await WaitForTunAdapterAsync(aetherProc, sbProc, iface, TimeSpan.FromSeconds(15), ct);
                return (actualName, sbProc);
            }
            catch (Exception ex) when (i < candidates.Length - 1 && !ct.IsCancellationRequested && IsProcessRunning(aetherProc))
            {
                lastEx = ex;
                Log($"TUN attempt '{iface}' failed, cleaning up and trying fallback...");
                _supervisor.StopProcess(sbProc);
                WintunCleanup.RemoveStaleQ99Adapters(Log);
                await Task.Delay(450, ct);
            }
        }

        throw lastEx ?? new InvalidOperationException("Failed to start sing-box TUN adapter.");
    }

    private void StartWatchdog()
    {
        StopWatchdog();
        var cts = new CancellationTokenSource();
        _watchdogCts = cts;
        _ = WatchdogLoopAsync(cts.Token);
    }

    private void StopWatchdog()
    {
        var old = Interlocked.Exchange(ref _watchdogCts, null);
        if (old != null)
        {
            try { old.Cancel(); } catch { }
            old.Dispose();
        }
    }

    private async Task WatchdogLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                if (_userStopping || _disposed) return;

                bool aetherDead = _activeAether == null || !IsProcessRunning(_activeAether);
                bool sbDead = _activeSingBox == null || !IsProcessRunning(_activeSingBox);

                if (aetherDead || sbDead)
                {
                    Log(aetherDead
                        ? "Aether core exited unexpectedly. Attempting reconnect..."
                        : "sing-box TUN exited unexpectedly. Attempting reconnect...");
                    await HandleUnexpectedDropAsync(ct);
                    return;
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task HandleUnexpectedDropAsync(CancellationToken ct)
    {
        if (_userStopping || _disposed || _activeCfg == null) return;

        SetState(ConnectionState.Reconnecting);
        ReportProgress(35, "Connection lost, reconnecting...");

        for (int attempt = 1; attempt <= 2 && !ct.IsCancellationRequested && !_userStopping; attempt++)
        {
            try
            {
                _supervisor.StopAll();
                _activeAether = null;
                _activeSingBox = null;
                WintunCleanup.RemoveStaleQ99Adapters();
                await Task.Delay(1500, ct);

                ReportProgress(45, $"Reconnecting (attempt {attempt}/2)...");
                await ConnectInternalAsync(_activeCfg, ct);
                return;
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex)
            {
                Log($"Auto-reconnect attempt {attempt} failed: {ex.Message}");
            }
        }

        if (!_userStopping && !_disposed)
        {
            Disconnect();
            ConnectionLost?.Invoke("Tunnel connection dropped and automatic reconnect failed.");
        }
    }

    [GeneratedRegex(@"(\d{1,3})%")]
    private static partial Regex PercentRegex();

    private void OnCoreOutput(string msg)
    {
        Log($"[aether] {msg}");
        if (_userStopping || _disposed) return;

        if (State == ConnectionState.Connecting)
        {
            if (_activeCfg?.Mode == CoreMode.TorViaAether)
            {
                var m = PercentRegex().Match(msg);
                if (m.Success && int.TryParse(m.Groups[1].Value, out int pct))
                {
                    pct = Math.Clamp(pct, 0, 100);
                    _liveTorHint = $"Tor bootstrap {pct}%";
                    int bar = 50 + (pct * 30 / 100);
                    ReportProgress(bar, _liveTorHint + "...");
                }
                else if (msg.Contains("bridge", StringComparison.OrdinalIgnoreCase) ||
                         msg.Contains("onionoo", StringComparison.OrdinalIgnoreCase))
                {
                    _liveTorHint = "Fetching Tor bridges/relays";
                    ReportProgress(60, _liveTorHint + "...");
                }
            }
            return;
        }

        if (State == ConnectionState.Connected &&
            msg.Contains("reconnect", StringComparison.OrdinalIgnoreCase))
        {
            SetState(ConnectionState.Reconnecting);
            ReportProgress(60, "Core reconnecting...");
        }
        else if (State == ConnectionState.Reconnecting &&
                 (msg.Contains("connected", StringComparison.OrdinalIgnoreCase) ||
                  msg.Contains("listening", StringComparison.OrdinalIgnoreCase) ||
                  msg.Contains("ready", StringComparison.OrdinalIgnoreCase)))
        {
            SetState(ConnectionState.Connected);
            ReportProgress(100, "Connected");
        }
    }

    private void HookNetworkChange(bool subscribe)
    {
        if (subscribe && !_networkHooked)
        {
            NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
            _networkHooked = true;
        }
        else if (!subscribe && _networkHooked)
        {
            NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged;
            _networkHooked = false;
        }
    }

    private void OnNetworkAddressChanged(object? sender, EventArgs e)
    {
        if (_disposed || _userStopping || State != ConnectionState.Connected || _activeCfg?.EnableDnsLeakGuard != true)
            return;

        try { _leakGuard.EnableDnsLeakBlock(ActiveTunInterfaceName); }
        catch { }
    }

    public void Disconnect()
    {
        _userStopping = true;
        StopWatchdog();
        HookNetworkChange(false);

        _activeAether = null;
        _activeSingBox = null;
        _liveTorHint = null;

        _supervisor.StopAll();
        _leakGuard.CleanupStaleRules();
        CleanupRuntimeArtifacts();
        WintunCleanup.RemoveStaleQ99Adapters();
        EnsureCacheClean(logAlways: false);
        ActiveTunInterfaceName = SingBoxConfigBuilder.TunInterfaceName;
        ReportProgress(0, "Disconnected");

        if (State != ConnectionState.Disconnected)
        {
            SetState(ConnectionState.Disconnected);
            Log("Disconnected (gateway cache cleared).");
        }
    }

    public int ClearGatewayCache(bool silent = false)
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

        if (!silent || removed > 0)
            Log($"Cleared {removed} cached gateway file(s).");

        return removed;
    }

    private void EnsureCacheClean(bool logAlways)
    {
        CleanupRuntimeArtifacts();
        int removed = ClearGatewayCache(silent: true);
        int remaining = Directory.Exists(AppPaths.AetherDir)
            ? Directory.GetFiles(AppPaths.AetherDir, "*-lastconn.toml").Length
            : 0;

        if (logAlways || removed > 0)
            Log($"Cache check: cleared {removed}, remaining {remaining} cached gateway file(s).");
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

    private void ValidateRequiredBinaries(Q99Settings cfg)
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

        if (cfg.Mode == CoreMode.TorViaAether)
        {
            string lyrebirdDirect = Path.Combine(AppPaths.CoresDir, "lyrebird.exe");
            string lyrebirdPt = Path.Combine(AppPaths.CoresDir, "pt", "lyrebird.exe");
            if (!File.Exists(lyrebirdDirect) && !File.Exists(lyrebirdPt))
                Log("Warning: pt/lyrebird.exe not found; obfs4/webtunnel Tor bridges may not work.");
        }
    }

    private static void EnsureExists(string file)
    {
        string full = Path.Combine(AppPaths.CoresDir, file);
        if (!File.Exists(full))
            throw new FileNotFoundException($"Required file missing in bin-cores/: {file}", full);
    }

    private async Task WaitForPortAsync(Process proc, int port, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            ThrowIfExited(proc, "Core");

            try
            {
                using var tcp = new TcpClient();
                await tcp.ConnectAsync("127.0.0.1", port, ct);
                return;
            }
            catch (SocketException)
            {
                await Task.Delay(300, ct);
            }
        }
        throw new TimeoutException($"Core did not open local port 127.0.0.1:{port} in time.{FormatLastLineHint()}");
    }

    private async Task VerifySocksConnectivityAsync(Process proc, int socksPort, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        int attempt = 0;

        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            ThrowIfExited(proc, "Core");

            attempt++;
            string stageText = !string.IsNullOrEmpty(_liveTorHint)
                ? $"{_liveTorHint} (verifying {attempt})..."
                : $"Verifying internet through tunnel (try {attempt})...";

            int progress = Math.Min(82, 56 + Math.Min(24, attempt * 2));
            ReportProgress(progress, stageText);

            string host = attempt % 2 == 1 ? "cp.cloudflare.com" : "www.gstatic.com";
            if (await ProbeHttpThroughSocks5Async(socksPort, host, 80, "/generate_204", ct))
            {
                Log($"Connectivity probe succeeded via {host} (attempt {attempt}).");
                return;
            }

            await Task.Delay(1800, ct);
        }

        throw new TimeoutException(
            $"Core started but could not reach the internet within {timeout.TotalSeconds:0}s.{FormatLastLineHint()}");
    }

    private static async Task<bool> ProbeHttpThroughSocks5Async(
        int socksPort, string targetHost, int targetPort, string path, CancellationToken ct)
    {
        using var probeCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        probeCts.CancelAfter(TimeSpan.FromSeconds(8));

        try
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync("127.0.0.1", socksPort, probeCts.Token);
            using var stream = tcp.GetStream();

            await stream.WriteAsync(new byte[] { 0x05, 0x01, 0x00 }, probeCts.Token);
            byte[] greet = new byte[2];
            await stream.ReadExactlyAsync(greet, probeCts.Token);
            if (greet[0] != 0x05 || greet[1] != 0x00)
                return false;

            byte[] hostBytes = Encoding.ASCII.GetBytes(targetHost);
            byte[] req = new byte[4 + 1 + hostBytes.Length + 2];
            req[0] = 0x05;
            req[1] = 0x01;
            req[2] = 0x00;
            req[3] = 0x03;
            req[4] = (byte)hostBytes.Length;
            Buffer.BlockCopy(hostBytes, 0, req, 5, hostBytes.Length);
            req[^2] = (byte)(targetPort >> 8);
            req[^1] = (byte)(targetPort & 0xFF);
            await stream.WriteAsync(req, probeCts.Token);

            byte[] head = new byte[4];
            await stream.ReadExactlyAsync(head, probeCts.Token);
            if (head[0] != 0x05 || head[1] != 0x00)
                return false;

            int addrLen;
            if (head[3] == 0x01) addrLen = 4;
            else if (head[3] == 0x04) addrLen = 16;
            else if (head[3] == 0x03)
            {
                byte[] lenBuf = new byte[1];
                await stream.ReadExactlyAsync(lenBuf, probeCts.Token);
                addrLen = lenBuf[0];
            }
            else return false;

            byte[] tail = new byte[addrLen + 2];
            await stream.ReadExactlyAsync(tail, probeCts.Token);

            string httpReq = $"GET {path} HTTP/1.1\r\nHost: {targetHost}\r\nUser-Agent: Q99-Probe\r\nConnection: close\r\n\r\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(httpReq), probeCts.Token);

            byte[] buf = new byte[64];
            int read = await stream.ReadAsync(buf, probeCts.Token);
            if (read <= 0) return false;

            string line = Encoding.ASCII.GetString(buf, 0, read);
            return line.StartsWith("HTTP/1.", StringComparison.OrdinalIgnoreCase) &&
                   (line.Contains(" 204 ") || line.Contains(" 200 "));
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return false;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return false;
        }
    }

    private async Task<string> WaitForTunAdapterAsync(
        Process aetherProc, Process sbProc, string expectedIface, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            ThrowIfExited(aetherProc, "Aether");
            ThrowIfExited(sbProc, "sing-box");

            var nics = NetworkInterface.GetAllNetworkInterfaces();
            var match = nics.FirstOrDefault(n =>
                (string.Equals(n.Name, expectedIface, StringComparison.OrdinalIgnoreCase) ||
                 n.Name.StartsWith(expectedIface + " ", StringComparison.OrdinalIgnoreCase) ||
                 n.Description.Contains("Wintun", StringComparison.OrdinalIgnoreCase)) &&
                n.OperationalStatus == OperationalStatus.Up);

            if (match != null)
                return match.Name;

            await Task.Delay(350, ct);
        }

        throw new TimeoutException($"TUN adapter '{expectedIface}' did not come up.{FormatLastLineHint()}");
    }

    private static bool IsProcessRunning(Process proc)
    {
        try { return !proc.HasExited; }
        catch { return false; }
    }

    private void ThrowIfExited(Process proc, string name)
    {
        try
        {
            if (proc.HasExited)
            {
                proc.WaitForExit(200);
                throw new InvalidOperationException($"{name} exited (code {proc.ExitCode}).{FormatLastLineHint()}");
            }
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch { }
    }

    private string FormatLastLineHint()
    {
        lock (_logLock)
        {
            if (_recentErrors.Count == 0) return "";
            return " Last log: " + _recentErrors.Last();
        }
    }

    private void SetState(ConnectionState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }

    private void ReportProgress(int percent, string stage) =>
        ProgressChanged?.Invoke(new ConnectionProgress(percent, stage));

    private void Log(string line)
    {
        if (_disposed) return;

        string entry = $"{DateTime.Now:HH:mm:ss} {line}";
        lock (_logLock)
        {
            if (_logs.Count >= MaxLogLines)
                _logs.Dequeue();
            _logs.Enqueue(entry);

            if (_recentErrors.Count >= 6)
                _recentErrors.Dequeue();
            _recentErrors.Enqueue(line);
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
