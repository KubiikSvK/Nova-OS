using System.Security.Cryptography;

namespace NovaOS.Builder.Services;

/// <summary>
/// Verifies that the bundled Fido.ps1 script matches the pinned/trusted SHA-256 hash
/// before it is executed. Fido is only allowed to run when integrity checks pass.
/// </summary>
public interface IFidoIntegrityVerifier
{
    /// <summary>
    /// Trusted SHA-256 hash of the pinned Fido.ps1 (lowercase hex, 64 chars).
    /// </summary>
    string TrustedHash { get; }

    /// <summary>
    /// Computes the SHA-256 hash of the file at <paramref name="scriptPath"/> and compares
    /// it to <see cref="TrustedHash"/>. Returns <c>true</c> only on an exact match.
    /// </summary>
    Task<bool> VerifyAsync(string scriptPath, CancellationToken cancellationToken = default);
}
