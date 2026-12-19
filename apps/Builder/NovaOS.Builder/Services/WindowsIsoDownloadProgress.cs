namespace NovaOS.Builder.Services;

public sealed class WindowsIsoDownloadProgress
{
    public long BytesReceived { get; set; }
    public long? TotalBytes { get; set; }
    public double? Percent => TotalBytes.HasValue && TotalBytes.Value > 0
        ? (double)BytesReceived / TotalBytes.Value * 100.0
        : null;
    public double SpeedBytesPerSec { get; set; }
    public TimeSpan? Eta => TotalBytes.HasValue && SpeedBytesPerSec > 0 && TotalBytes.Value > BytesReceived
        ? TimeSpan.FromSeconds((TotalBytes.Value - BytesReceived) / SpeedBytesPerSec)
        : null;
    public WindowsIsoDownloadState State { get; set; } = WindowsIsoDownloadState.Idle;
}

public enum WindowsIsoDownloadState
{
    Idle,
    Running,
    Completed,
    Cancelled,
    Failed,
}