using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text.Json;
using Q99.Models;

namespace Q99.Services.Telemetry;

public sealed class StatsMonitor : IDisposable
{
    private string _tunName;
    private readonly Func<bool> _isTunnelConnected;
    private readonly HttpClient _http;
    private CancellationTokenSource? _cts;

    private NetworkInterface? _cachedNic;
    private long _baseRx;
    private long _baseTx;
    private long _prevRx;
    private long _prevTx;
    private bool _baselineSet;
    private int? _lastPingMs;
    private int _pingInFlight;
    private bool _disposed;

    public event Action<TrafficStats>? StatsUpdated;
    public event Action<string?>? ExitAddressUpdated;

    public StatsMonitor(string tunInterfaceName, Func<bool>? isTunnelConnected = null)
    {
        _tunName = tunInterfaceName;
        _isTunnelConnected = isTunnelConnected ?? (() => true);
        var handler = new SocketsHttpHandler
        {
            UseProxy = false,
            PooledConnectionLifetime = TimeSpan.FromSeconds(30),
            MaxConnectionsPerServer = 2
        };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(5) };
    }

    public void Start(string? tunInterfaceName = null)
    {
        if (_disposed) return;
        Stop();

        if (!string.IsNullOrWhiteSpace(tunInterfaceName))
            _tunName = tunInterfaceName;

        _cachedNic = null;
        _baselineSet = false;
        _lastPingMs = null;

        var cts = new CancellationTokenSource();
        _cts = cts;
        ExitAddressUpdated?.Invoke("Resolving IP...");
        _ = RunLoopAsync(cts.Token);
        _ = FetchExitAddressAsync(cts.Token);
    }

    public void Stop()
    {
        var cts = Interlocked.Exchange(ref _cts, null);
        if (cts != null)
        {
            try { cts.Cancel(); } catch { }
            cts.Dispose();
        }
        _cachedNic = null;
        StatsUpdated?.Invoke(new TrafficStats(0, 0, 0, 0, null));
        ExitAddressUpdated?.Invoke(null);
    }

    private async Task RunLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        int tick = 0;

        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                var nic = ResolveTunInterface();
                double downSpeed = 0;
                double upSpeed = 0;
                long totalRx = 0;
                long totalTx = 0;

                if (nic != null)
                {
                    try
                    {
                        var stats = nic.GetIPStatistics();
                        long rx = stats.BytesReceived;
                        long tx = stats.BytesSent;

                        if (!_baselineSet)
                        {
                            _baseRx = _prevRx = rx;
                            _baseTx = _prevTx = tx;
                            _baselineSet = true;
                        }
                        else
                        {
                            downSpeed = Math.Max(0, rx - _prevRx);
                            upSpeed = Math.Max(0, tx - _prevTx);
                            _prevRx = rx;
                            _prevTx = tx;
                            totalRx = Math.Max(0, rx - _baseRx);
                            totalTx = Math.Max(0, tx - _baseTx);
                        }

                        if (tick % 5 == 0 && _isTunnelConnected() && Interlocked.CompareExchange(ref _pingInFlight, 1, 0) == 0)
                            _ = UpdatePingAsync(ct);
                    }
                    catch
                    {
                        _cachedNic = null;
                    }
                }

                StatsUpdated?.Invoke(new TrafficStats(downSpeed, upSpeed, totalRx, totalTx, _lastPingMs));
                tick++;
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task FetchExitAddressAsync(CancellationToken ct)
    {
        for (int attempt = 0; attempt < 3 && !ct.IsCancellationRequested; attempt++)
        {
            if (attempt > 0)
            {
                try { await Task.Delay(2000, ct); }
                catch (OperationCanceledException) { return; }
            }

            if (!_isTunnelConnected() || ResolveTunInterface() == null)
                continue;

            string? info = await TryFetchFromCloudflareTraceAsync(ct)
                        ?? await TryFetchFromIpWhoIsAsync(ct)
                        ?? await TryFetchFromIpifyAsync(ct);

            if (!string.IsNullOrEmpty(info))
            {
                if (!ct.IsCancellationRequested && _isTunnelConnected())
                    ExitAddressUpdated?.Invoke(info);
                return;
            }
        }

        if (!ct.IsCancellationRequested && _isTunnelConnected())
            ExitAddressUpdated?.Invoke("IP unavailable");
    }

    private async Task<string?> TryFetchFromCloudflareTraceAsync(CancellationToken ct)
    {
        if (!_isTunnelConnected()) return null;
        try
        {
            string body = await _http.GetStringAsync("https://1.1.1.1/cdn-cgi/trace", ct);
            string? ip = null;
            string? loc = null;

            foreach (var rawLine in body.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();
                if (line.StartsWith("ip=", StringComparison.Ordinal))
                    ip = line[3..].Trim();
                else if (line.StartsWith("loc=", StringComparison.Ordinal))
                    loc = line[4..].Trim();
            }

            if (IPAddress.TryParse(ip, out _))
                return string.IsNullOrWhiteSpace(loc) ? ip : $"{ip} · {loc.ToUpperInvariant()}";
        }
        catch { }

        return null;
    }

    private async Task<string?> TryFetchFromIpWhoIsAsync(CancellationToken ct)
    {
        if (!_isTunnelConnected()) return null;
        try
        {
            string json = await _http.GetStringAsync("https://ipwho.is/", ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("success", out var ok) && !ok.GetBoolean())
                return null;

            string? ip = root.TryGetProperty("ip", out var ipEl) ? ipEl.GetString() : null;
            string? cc = root.TryGetProperty("country_code", out var ccEl) ? ccEl.GetString() : null;

            if (IPAddress.TryParse(ip, out _))
                return string.IsNullOrWhiteSpace(cc) ? ip : $"{ip} · {cc.ToUpperInvariant()}";
        }
        catch { }

        return null;
    }

    private async Task<string?> TryFetchFromIpifyAsync(CancellationToken ct)
    {
        if (!_isTunnelConnected()) return null;
        try
        {
            string ip = (await _http.GetStringAsync("https://api.ipify.org", ct)).Trim();
            if (IPAddress.TryParse(ip, out _))
                return ip;
        }
        catch { }

        return null;
    }

    private NetworkInterface? ResolveTunInterface()
    {
        if (_cachedNic != null)
            return _cachedNic;

        try
        {
            _cachedNic = NetworkInterface.GetAllNetworkInterfaces()
                .FirstOrDefault(n =>
                    string.Equals(n.Name, _tunName, StringComparison.OrdinalIgnoreCase) &&
                    n.OperationalStatus == OperationalStatus.Up);
            return _cachedNic;
        }
        catch
        {
            return null;
        }
    }

    public static string FormatSpeed(double bytesPerSec) => $"{FormatBytes((long)bytesPerSec)}/s";

    public static string FormatBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double val = bytes;
        int idx = 0;
        while (val >= 1024 && idx < units.Length - 1)
        {
            val /= 1024;
            idx++;
        }
        return idx == 0 ? $"{val:0} {units[idx]}" : $"{val:0.0} {units[idx]}";
    }

    private async Task UpdatePingAsync(CancellationToken ct)
    {
        try
        {
            if (!_isTunnelConnected() || ResolveTunInterface() == null)
            {
                _lastPingMs = null;
                return;
            }

            var sw = Stopwatch.StartNew();
            using var resp = await _http.GetAsync("http://cp.cloudflare.com/generate_204", HttpCompletionOption.ResponseHeadersRead, ct);
            sw.Stop();
            _lastPingMs = resp.IsSuccessStatusCode ? (int)sw.ElapsedMilliseconds : null;
        }
        catch
        {
            _lastPingMs = null;
        }
        finally
        {
            Interlocked.Exchange(ref _pingInFlight, 0);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        _http.Dispose();
    }
}
