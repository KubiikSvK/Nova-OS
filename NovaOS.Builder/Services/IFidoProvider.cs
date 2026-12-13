namespace NovaOS.Builder.Services;

/// <summary>
/// Resolves a single official Windows ISO download URL via the pinned Fido PowerShell script.
/// Fido is used strictly as a URL resolver; its internal BITS downloader is never invoked.
/// </summary>
public interface IFidoProvider
{
    Task<FidoResult> ResolveUrlAsync(
        string windowsVersion,
        string edition,
        string language,
        string architecture,
        CancellationToken cancellationToken = default);
}