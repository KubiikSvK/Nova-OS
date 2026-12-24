namespace Nova.Platform.Security;

/// <summary>
/// Result of validating that a path is contained within an allowed workspace boundary.
/// </summary>
/// <param name="Allowed">True when the path is safely contained.</param>
/// <param name="ResolvedPath">The fully resolved, canonical path.</param>
/// <param name="ErrorCode">Platform error code when not allowed.</param>
/// <param name="Message">Human-readable description.</param>
public readonly record struct PathContainmentResult(
    bool Allowed,
    string? ResolvedPath,
    string? ErrorCode,
    string? Message)
{
    public static PathContainmentResult AllowedResult(string resolvedPath)
        => new(true, resolvedPath, null, null);

    public static PathContainmentResult DeniedResult(string errorCode, string message)
        => new(false, null, errorCode, message);
}

/// <summary>
/// Validates that file system paths remain within an allowed workspace boundary.
/// Uses Windows native handle-based access where available to avoid TOCTOU races
/// between path validation and file access.
/// </summary>
public interface IPathValidator
{
    /// <summary>
    /// Validates that <paramref name="candidatePath"/> is contained within the
    /// allowed workspace root. Returns the resolved canonical path when allowed.
    /// </summary>
    PathContainmentResult Validate(string candidatePath);

    /// <summary>
    /// Returns the canonical workspace root path.
    /// </summary>
    string WorkspaceRoot { get; }
}

/// <summary>
/// Decision returned by a policy check.
/// </summary>
/// <param name="Decision">The policy decision.</param>
/// <param name="Reason">Human-readable reason for the decision.</param>
/// <param name="ErrorCode">Platform error code when denied.</param>
public readonly record struct PolicyDecisionResult(
    PolicyDecision Decision,
    string Reason,
    string? ErrorCode)
{
    public static PolicyDecisionResult Allowed(string reason = "Allowed")
        => new(PolicyDecision.Allowed, reason, null);

    public static PolicyDecisionResult Denied(string reason, string errorCode = ErrorCodes.PolicyDenied)
        => new(PolicyDecision.Denied, reason, errorCode);

    public static PolicyDecisionResult RequiresAuthorization(string reason)
        => new(PolicyDecision.RequiresAuthorization, reason, ErrorCodes.OwnerAuthorizationRequired);

    public static PolicyDecisionResult Escalated(string reason)
        => new(PolicyDecision.Escalated, reason, null);
}

/// <summary>
/// Evaluates authorization policies for operations. Applications own their
/// policy; this provides the mechanism and contracts.
/// </summary>
public interface IPolicyEngine
{
    /// <summary>Evaluates whether the requested operation is allowed.</param>
    PolicyDecisionResult Evaluate(string operation, IReadOnlyDictionary<string, string>? context = null);
}

/// <summary>
/// Abstraction over OS-protected secret storage. Secrets are never inline
/// configuration values; they are references resolved through this abstraction.
/// </summary>
public interface ISecretStore
{
    /// <summary>Retrieves a secret by reference name.</summary>
    /// <param name="reference">Secret reference name.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The secret value, or null if not found.</returns>
    Task<string?> GetSecretAsync(string reference, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a secret reference exists.</summary>
    Task<bool> ContainsAsync(string reference, CancellationToken cancellationToken = default);
}

/// <summary>
/// A no-op secret store for environments where no OS-protected storage is
/// configured. All lookups return null.
/// </summary>
public sealed class NullSecretStore : ISecretStore
{
    public Task<string?> GetSecretAsync(string reference, CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);

    public Task<bool> ContainsAsync(string reference, CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}
