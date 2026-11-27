namespace Q99.Models;

public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}

public sealed record TrafficStats(
    double DownloadBytesPerSec,
    double UploadBytesPerSec,
    long TotalReceivedBytes,
    long TotalSentBytes,
    int? PingMs);
