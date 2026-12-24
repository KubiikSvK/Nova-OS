namespace Nova.Platform.Diagnostics;

/// <summary>
/// The result of a health check against an external dependency or subsystem.
/// </summary>
/// <param name="Name">Name of the checked component.</param>
/// <param name="Healthy">True when the component is healthy.</param>
/// <param name="Latency">Measured latency, if any.</param>
/// <param name="Message">Human-readable description.</param>
/// <param name="ErrorCode">Platform error code, if unhealthy.</param>
/// <param name="Properties">Redacted, safe diagnostic properties.</param>
public readonly record struct HealthCheckResult(
    string Name,
    bool Healthy,
    TimeSpan? Latency,
    string Message,
    string? ErrorCode,
    IReadOnlyDictionary<string, string>? Properties)
{
    public static HealthCheckResult HealthyResult(string name, string message, TimeSpan? latency = null,
        IReadOnlyDictionary<string, string>? properties = null)
        => new(name, true, latency, message, null, properties);

    public static HealthCheckResult UnhealthyResult(string name, string message, string errorCode,
        TimeSpan? latency = null, IReadOnlyDictionary<string, string>? properties = null)
        => new(name, false, latency, message, errorCode, properties);
}

/// <summary>
/// Performs a health check against an external dependency.
/// </summary>
public interface IHealthCheck
{
    /// <summary>The name of the component being checked.</summary>
    string Name { get; }

    /// <summary>Runs the health check and returns the result.</summary>
    /// <param name="cancellationToken">Token to cancel the check.</param>
    Task<HealthCheckResult> CheckAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Aggregates health check results into an overall status.
/// </summary>
public static class HealthAggregator
{
    /// <summary>Combines multiple results into an overall status.</summary>
    public static (bool Healthy, IReadOnlyList<HealthCheckResult> Results) Aggregate(
        IEnumerable<HealthCheckResult> results)
    {
        var list = results.ToList().AsReadOnly();
        return (list.All(r => r.Healthy), list);
    }
}
