namespace NovaOS.Builder.Models;

public sealed class WindowsDownloadOption
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Product { get; set; } = string.Empty;       // "Windows 11", "Windows 10"
    public string Version { get; set; } = string.Empty;       // e.g. "24H2"
    public string Architecture { get; set; } = "x64";        // x64 / arm64
    public string Language { get; set; } = "en-US";
    public string Edition { get; set; } = string.Empty;
    public string Source { get; set; } = "Microsoft";        // always Microsoft official
}

public sealed class WindowsDownloadInfo
{
    public string DownloadUrl { get; set; } = string.Empty;   // short-lived, obtained dynamically, never hardcoded
    public DateTime ExpiresUtc { get; set; }
    public string Sha256 { get; set; } = string.Empty;       // reference if published by Microsoft
    public long SizeBytes { get; set; }
    public string FileName { get; set; } = string.Empty;
}

public sealed class DownloadProgress
{
    public long BytesReceived { get; set; }
    public long TotalBytes { get; set; }
    public double Percent => TotalBytes > 0 ? (double)BytesReceived / TotalBytes * 100.0 : 0;
    public double SpeedBytesPerSec { get; set; }
    public TimeSpan Eta { get; set; }
}