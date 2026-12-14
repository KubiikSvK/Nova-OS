using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Http;
using System.Net.Http;

namespace NovaOS.Builder.Services;

public sealed class WindowsIsoDownloadService : IWindowsIsoDownloadService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly WindowsIsoDownloadOptions _options;

    public WindowsIsoDownloadService(IHttpClientFactory httpFactory, WindowsIsoDownloadOptions options)
    {
        _httpFactory = httpFactory ?? throw new ArgumentNullException(nameof(httpFactory));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<WindowsIsoDownloadResult> DownloadAsync(
        string sourceUrl,
        string destinationDirectory,
        string desiredFileName,
        IProgress<WindowsIsoDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceUrl) || !Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return Fail(WindowsIsoDownloadStatus.InvalidInput, 0, null, "Invalid or unsupported source URL.");

        if (string.IsNullOrWhiteSpace(destinationDirectory) || !Directory.Exists(destinationDirectory))
            return Fail(WindowsIsoDownloadStatus.InvalidInput, 0, null, "Destination directory does not exist.");

        if (!TryValidateDestination(destinationDirectory, desiredFileName, out var finalPath, out var safeName, out var errorCode))
            return Fail(WindowsIsoDownloadStatus.InvalidInput, 0, null, errorCode);

        if (File.Exists(finalPath))
            return new WindowsIsoDownloadResult { Status = WindowsIsoDownloadStatus.DestinationConflict, FilePath = finalPath, Error = "Destination file already exists." };

        var tempName = $".{safeName}.novaos.tmp-{Guid.NewGuid():N}";
        var tempPath = Path.Combine(destinationDirectory, tempName);

        long bytesReceived = 0;
        long? totalBytes = null;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        DateTime lastReport = DateTime.UtcNow;

        try
        {
            var client = _httpFactory.CreateClient(_options.HttpClientName);
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return Fail(WindowsIsoDownloadStatus.HttpError, bytesReceived, totalBytes, $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}");

            totalBytes = response.Content.Headers.ContentLength;

            await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var fileStream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, _options.BufferSize, useAsync: true);

            var buffer = new byte[_options.BufferSize];
            int read;
            while ((read = await contentStream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                bytesReceived += read;

                var now = DateTime.UtcNow;
                if ((now - lastReport).TotalMilliseconds >= _options.ProgressReportIntervalMs)
                {
                    var elapsed = stopwatch.Elapsed.TotalSeconds;
                    var speed = elapsed > 0 ? bytesReceived / elapsed : 0;
                    progress?.Report(new WindowsIsoDownloadProgress
                    {
                        BytesReceived = bytesReceived,
                        TotalBytes = totalBytes,
                        SpeedBytesPerSec = speed,
                        State = WindowsIsoDownloadState.Running,
                    });
                    lastReport = now;
                }
            }

            await fileStream.FlushAsync(cancellationToken);
            fileStream.Close();

            if (totalBytes.HasValue && bytesReceived != totalBytes.Value)
            {
                TryDelete(tempPath);
                return Fail(WindowsIsoDownloadStatus.NetworkError, bytesReceived, totalBytes, "Downloaded byte count does not match Content-Length.");
            }

            // final conflict check (TOCTOU)
            if (File.Exists(finalPath))
            {
                TryDelete(tempPath);
                return new WindowsIsoDownloadResult { Status = WindowsIsoDownloadStatus.DestinationConflict, FilePath = finalPath, BytesDownloaded = bytesReceived, TotalBytes = totalBytes, Error = "Destination file appeared during download." };
            }

            File.Move(tempPath, finalPath, overwrite: false);
            progress?.Report(new WindowsIsoDownloadProgress { BytesReceived = bytesReceived, TotalBytes = totalBytes, SpeedBytesPerSec = 0, State = WindowsIsoDownloadState.Completed });

            return new WindowsIsoDownloadResult { Status = WindowsIsoDownloadStatus.Success, FilePath = finalPath, BytesDownloaded = bytesReceived, TotalBytes = totalBytes };
        }
        catch (OperationCanceledException)
        {
            TryDelete(tempPath);
            return new WindowsIsoDownloadResult { Status = WindowsIsoDownloadStatus.Cancelled, BytesDownloaded = bytesReceived, TotalBytes = totalBytes, Error = "Download cancelled." };
        }
        catch (HttpRequestException ex)
        {
            TryDelete(tempPath);
            return new WindowsIsoDownloadResult { Status = WindowsIsoDownloadStatus.NetworkError, BytesDownloaded = bytesReceived, TotalBytes = totalBytes, Error = ex.Message };
        }
        catch (IOException ex)
        {
            TryDelete(tempPath);
            return new WindowsIsoDownloadResult { Status = WindowsIsoDownloadStatus.FilesystemError, BytesDownloaded = bytesReceived, TotalBytes = totalBytes, Error = ex.Message };
        }
        catch (Exception ex)
        {
            TryDelete(tempPath);
            return new WindowsIsoDownloadResult { Status = WindowsIsoDownloadStatus.UnexpectedError, BytesDownloaded = bytesReceived, TotalBytes = totalBytes, Error = ex.Message };
        }
    }

    private static readonly char[] WindowsInvalidFileNameChars = { '"', '<', '>', '|', '\0', (char)1, (char)2, (char)3, (char)4, (char)5, (char)6, (char)7, (char)8, (char)9, (char)10, (char)11, (char)12, (char)13, (char)14, (char)15, (char)16, (char)17, (char)18, (char)19, (char)20, (char)21, (char)22, (char)23, (char)24, (char)25, (char)26, (char)27, (char)28, (char)29, (char)30, (char)31, ':', '*', '?', '\\', '/' };

    private static bool TryValidateDestination(string destinationDirectory, string desiredFileName, out string finalPath, out string safeName, out string errorCode)
    {
        finalPath = string.Empty;
        safeName = string.Empty;
        errorCode = "Invalid destination filename.";

        if (string.IsNullOrWhiteSpace(desiredFileName))
            return false;

        // Reject any path separators or rooted paths in the filename
        if (desiredFileName.Contains('/') || desiredFileName.Contains('\\') ||
            Path.IsPathRooted(desiredFileName))
            return false;

        // Reject traversal attempts
        if (desiredFileName.Contains(".."))
            return false;

        // Reject invalid filename characters (Windows set, platform-agnostic)
        if (desiredFileName.Any(c => WindowsInvalidFileNameChars.Contains(c)))
            return false;

        safeName = desiredFileName.Trim();
        if (string.IsNullOrWhiteSpace(safeName))
            return false;

        // Require .iso extension
        if (!safeName.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))
            return false;

        // Normalize and ensure final path stays inside destination directory
        string normalizedDir;
        string final;
        try
        {
            normalizedDir = Path.GetFullPath(destinationDirectory);
            final = Path.GetFullPath(Path.Combine(normalizedDir, safeName));
        }
        catch (Exception)
        {
            return false;
        }

        // Case-insensitive comparison on Windows; ensure trailing separator so that
        // "C:\dir" does not falsely match "C:\directory".
        var dirWithSep = normalizedDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!final.StartsWith(dirWithSep, StringComparison.OrdinalIgnoreCase))
            return false;

        finalPath = final;
        errorCode = string.Empty;
        return true;
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    private static WindowsIsoDownloadResult Fail(WindowsIsoDownloadStatus status, long bytes, long? total, string error) =>
        new WindowsIsoDownloadResult { Status = status, BytesDownloaded = bytes, TotalBytes = total, Error = error };
}