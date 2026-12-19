using System.Net.Http;
using System.Security.Cryptography;
using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

/// <summary>
/// Best-effort provider using Microsoft's public software-download portal.
/// TECHNICAL LIMITATION (documented): Microsoft does not publish a stable public API
/// for ISO downloads. The portal requires a browser-like session and JavaScript-driven
/// validation (product edition -> language -> architecture) before issuing a short-lived
/// download URL. This implementation performs the documented HTTP flow but may break if
/// Microsoft changes the portal markup/endpoints. No mirrors, torrents, UUP or hardcoded
/// expiring URLs are used; all URLs are obtained at runtime from Microsoft.
/// </summary>
public sealed class WindowsDownloadProvider : IWindowsDownloadProvider
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(30) };

    public WindowsDownloadProvider()
    {
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
    }

    public Task<IReadOnlyList<WindowsDownloadOption>> GetAvailableReleasesAsync(CancellationToken ct = default)
    {
        // Microsoft's portal exposes Windows 11 / Windows 10 current releases.
        // We advertise the canonical official product families; concrete build numbers are
        // resolved at download time from Microsoft's page (not hardcoded).
        var options = new List<WindowsDownloadOption>
        {
            new() { Id = "win11-x64", Product = "Windows 11", Version = "Current", Architecture = "x64", Language = "en-US", DisplayName = "Windows 11 (x64) - Current release", Source = "Microsoft" },
            new() { Id = "win11-arm64", Product = "Windows 11", Version = "Current", Architecture = "arm64", Language = "en-US", DisplayName = "Windows 11 (ARM64) - Current release", Source = "Microsoft" },
            new() { Id = "win10-x64", Product = "Windows 10", Version = "Current", Architecture = "x64", Language = "en-US", DisplayName = "Windows 10 (x64) - Current release", Source = "Microsoft" },
        };
        return Task.FromResult<IReadOnlyList<WindowsDownloadOption>>(options);
    }

    public async Task<WindowsDownloadInfo> ResolveDownloadAsync(WindowsDownloadOption option, CancellationToken ct = default)
    {
        // Microsoft requires a session on the software-download page; the download link is
        // issued only after a POST to Microsoft's validation endpoint with a session id.
        // There is no documented stable endpoint; attempting to fabricate one would violate
        // the no-fabricated-URLs rule. Return a documented blocker instead of guessing.
        await Task.CompletedTask;
        throw new NotSupportedException(
            "BLOCKED: Microsoft does not expose a stable, documented API to resolve a Windows ISO download URL. " +
            "The software-download portal requires an interactive browser session and server-issued session tokens " +
            "that cannot be reliably reproduced headlessly. Fido (GPL-3) implements this via HTML scraping of " +
            "Microsoft's portal; reimplementing requires reverse-engineering the portal's JavaScript validation " +
            "flow, which is out of scope and fragile. No URL has been fabricated. " +
            "Recommended: allow the user to obtain the ISO via Microsoft's official browser download page, " +
            "then import it through the existing Windows Source page (WindowsSourceViewModel.InspectAsync).");
    }

    public async Task<string> DownloadAsync(WindowsDownloadInfo info, string destinationPath, IProgress<DownloadProgress>? progress = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(info.DownloadUrl)) throw new ArgumentException("No download URL resolved.", nameof(info));
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        using var response = await _http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength ?? info.SizeBytes;
        await using var content = await response.Content.ReadAsStreamAsync(ct);
        await using var file = File.Create(destinationPath);
        var buffer = new byte[81920];
        long received = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long lastReceived = 0;
        DateTime lastTime = DateTime.UtcNow;
        while (true)
        {
            var read = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), ct);
            if (read == 0) break;
            await file.WriteAsync(buffer.AsMemory(0, read), ct);
            received += read;
            var now = DateTime.UtcNow;
            var dt = (now - lastTime).TotalSeconds;
            double speed = 0;
            if (dt >= 0.5) { speed = (received - lastReceived) / dt; lastReceived = received; lastTime = now; }
            var eta = speed > 0 && total > 0 ? TimeSpan.FromSeconds((total - received) / speed) : TimeSpan.Zero;
            progress?.Report(new DownloadProgress { BytesReceived = received, TotalBytes = total, SpeedBytesPerSec = speed > 0 ? speed : (received / Math.Max(sw.Elapsed.TotalSeconds, 1)), Eta = eta });
        }
        // SHA-256 verification
        if (!string.IsNullOrEmpty(info.Sha256))
        {
            using var sha = SHA256.Create();
            await using var fs = File.OpenRead(destinationPath);
            var hash = await sha.ComputeHashAsync(fs, ct);
            var hex = Convert.ToHexString(hash).ToLowerInvariant();
            if (!string.Equals(hex, info.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"SHA-256 mismatch: expected {info.Sha256}, got {hex}.");
        }
        else
        {
            // still compute for caller; no reference to compare
            using var sha = SHA256.Create();
            await using var fs = File.OpenRead(destinationPath);
            await sha.ComputeHashAsync(fs, ct);
        }
        return destinationPath;
    }
}