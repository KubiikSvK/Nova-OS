namespace Nova.Autopilot.Host;

using Nova.Platform.Contracts;
using Nova.Platform.Security;

/// <summary>
/// A fail-closed policy engine that denies every operation by default. No
/// operation is authorized until an explicit allow rule is configured. Use this
/// as the default policy engine until a real authorization provider is wired in;
/// admin functionality must not be exposed without an authorization-aware
/// implementation.
/// </summary>
public sealed class FailClosedPolicyEngine : IPolicyEngine
{
    /// <inheritdoc/>
    public PolicyDecisionResult Evaluate(string operation, IReadOnlyDictionary<string, string>? context = null)
        => PolicyDecisionResult.Denied($"Operation '{operation}' is not authorized.", ErrorCodes.PolicyDenied);
}
