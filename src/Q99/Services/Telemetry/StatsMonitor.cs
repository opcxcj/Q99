using System.Diagnostics;
using System.Net.Http;
using System.Net.NetworkInformation;
using Q99.Models;

namespace Q99.Services.Telemetry;

public sealed class StatsMonitor : IDisposable
{
    private readonly string _tunName;
    private readonly HttpClient _http;
    private CancellationTokenSource? _cts;

    private long _baseRx;
    private long _baseTx;
    private long _prevRx;
    private long _prevTx;
    private bool _baselineSet;
    private int? _lastPingMs;

    public event Action<TrafficStats>? StatsUpdated;

    public StatsMonitor(string tunInterfaceName)
    {
        _tunName = tunInterfaceName;
        var handler = new SocketsHttpHandler { UseProxy = false };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(4) };
    }

    public void Start()
    {
        Stop();
        _baselineSet = false;
        _lastPingMs = null;
        _cts = new CancellationTokenSource();
        _ = RunLoopAsync(_cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        StatsUpdated?.Invoke(new TrafficStats(0, 0, 0, 0, null));
    }

    private async Task RunLoopAsync(CancellationToken ct)
    {
        int tick = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var nic = NetworkInterface.GetAllNetworkInterfaces()
                    .FirstOrDefault(n => string.Equals(n.Name, _tunName, StringComparison.OrdinalIgnoreCase)
                                         && n.OperationalStatus == OperationalStatus.Up);

                double downSpeed = 0;
                double upSpeed = 0;
                long totalRx = 0;
                long totalTx = 0;

                if (nic != null)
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
                }

                if (tick % 5 == 0)
                    _ = UpdatePingAsync(ct);

                StatsUpdated?.Invoke(new TrafficStats(downSpeed, upSpeed, totalRx, totalTx, _lastPingMs));
                tick++;
                await Task.Delay(1000, ct);
            }
            catch (OperationCanceledException) { break; }
            catch { await Task.Delay(1000, ct); }
        }
    }

    private async Task UpdatePingAsync(CancellationToken ct)
    {
        try
        {
            var sw = Stopwatch.StartNew();
            using var resp = await _http.GetAsync("http://cp.cloudflare.com/generate_204", ct);
            sw.Stop();
            if (resp.IsSuccessStatusCode)
                _lastPingMs = (int)sw.ElapsedMilliseconds;
        }
        catch
        {
            _lastPingMs = null;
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

    public void Dispose()
    {
        Stop();
        _http.Dispose();
    }
}
