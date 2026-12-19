using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

/// <summary>
/// Abstraction for discovering and downloading official Windows ISO media from Microsoft.
/// Implementations must use only official Microsoft mechanisms. No mirrors, torrents,
/// UUP, or hardcoded expiring URLs are permitted.
/// </summary>
public interface IWindowsDownloadProvider
{
    /// <summary>Discover currently available official Windows releases.</summary>
    Task<IReadOnlyList<WindowsDownloadOption>> GetAvailableReleasesAsync(CancellationToken ct = default);

    /// <summary>Resolve a short-lived official download URL + metadata for a chosen option.</summary>
    Task<WindowsDownloadInfo> ResolveDownloadAsync(WindowsDownloadOption option, CancellationToken ct = default);

    /// <summary>Download the ISO to destinationPath with progress reporting. Supports cancellation.</summary>
    Task<string> DownloadAsync(WindowsDownloadInfo info, string destinationPath, IProgress<DownloadProgress>? progress = null, CancellationToken ct = default);
}