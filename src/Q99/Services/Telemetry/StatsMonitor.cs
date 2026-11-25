using System.Diagnostics;
using System.Net.Http;
using System.Net.NetworkInformation;
using Q99.Models;

namespace Q99.Services.Telemetry;

public sealed class StatsMonitor : IDisposable
{
    private string _tunName;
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

    public StatsMonitor(string tunInterfaceName)
    {
        _tunName = tunInterfaceName;
        var handler = new SocketsHttpHandler
        {
            UseProxy = false,
            PooledConnectionLifetime = TimeSpan.FromSeconds(30),
            MaxConnectionsPerServer = 1
        };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(4) };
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
        _ = RunLoopAsync(cts.Token);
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

                        if (tick % 5 == 0 && Interlocked.CompareExchange(ref _pingInFlight, 1, 0) == 0)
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
