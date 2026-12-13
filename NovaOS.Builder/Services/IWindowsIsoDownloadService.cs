namespace NovaOS.Builder.Services;

public interface IWindowsIsoDownloadService
{
    Task<WindowsIsoDownloadResult> DownloadAsync(
        string sourceUrl,
        string destinationDirectory,
        string desiredFileName,
        IProgress<WindowsIsoDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default);
}