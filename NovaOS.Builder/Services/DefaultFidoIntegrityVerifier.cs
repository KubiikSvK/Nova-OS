using System.Security.Cryptography;

namespace NovaOS.Builder.Services;

/// <summary>
/// Default implementation that computes the SHA-256 of the bundled Fido.ps1 and
/// compares it against the pinned trusted hash.
/// </summary>
public sealed class DefaultFidoIntegrityVerifier : IFidoIntegrityVerifier
{
    /// <summary>
    /// Trusted SHA-256 of the pinned Fido.ps1 v1.72 (commit 266084e3765ab8bf96767bd55c51b0ee70934551).
    /// </summary>
    public const string PinnedFidoSha256 = "89a26b4a8be2721e610ba3f563ec44024e6cf7975938ee5b61d624d2bfbf4643";

    /// <summary>
    /// Maximum accepted size of the verified script. Guards against pathologically
    /// large files being hashed (memory/disk exhaustion). Fido.ps1 is ~52 KB.
    /// </summary>
    public const long MaxFileSizeBytes = 10L * 1024 * 1024;

    private readonly string _trustedHash;

    public DefaultFidoIntegrityVerifier() : this(PinnedFidoSha256) { }

    public DefaultFidoIntegrityVerifier(string trustedHash)
    {
        if (string.IsNullOrWhiteSpace(trustedHash) || trustedHash.Length != 64
            || !trustedHash.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
            throw new ArgumentException("Trusted hash must be a 64-character hex string.", nameof(trustedHash));
        _trustedHash = trustedHash.ToLowerInvariant();
    }

    public string TrustedHash => _trustedHash;

    public async Task<bool> VerifyAsync(string scriptPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scriptPath) || !File.Exists(scriptPath))
            return false;

        try
        {
            var info = new FileInfo(scriptPath);
            if (info.Length < 0 || info.Length > MaxFileSizeBytes)
                return false;

            using var sha = SHA256.Create();
            await using var stream = new FileStream(scriptPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            var hashBytes = await sha.ComputeHashAsync(stream, cancellationToken);
            var actual = Convert.ToHexString(hashBytes).ToLowerInvariant();
            return string.Equals(actual, _trustedHash, StringComparison.Ordinal);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return false;
        }
    }
}
