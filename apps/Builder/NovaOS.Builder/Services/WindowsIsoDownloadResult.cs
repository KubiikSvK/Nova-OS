namespace NovaOS.Builder.Services;

public sealed class WindowsIsoDownloadResult
{
    public WindowsIsoDownloadStatus Status { get; set; } = WindowsIsoDownloadStatus.Unknown;
    public string? FilePath { get; set; }
    public long BytesDownloaded { get; set; }
    public long? TotalBytes { get; set; }
    public string? Error { get; set; }
    public bool Success => Status == WindowsIsoDownloadStatus.Success;
}

public enum WindowsIsoDownloadStatus
{
    Unknown,
    Success,
    Cancelled,
    HttpError,
    NetworkError,
    DestinationConflict,
    InvalidInput,
    FilesystemError,
    UnexpectedError,
}