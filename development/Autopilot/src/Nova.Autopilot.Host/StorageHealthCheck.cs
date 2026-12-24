namespace Nova.Autopilot.Host;

using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;

/// <summary>
/// Health check for the SQLite storage subsystem. Verifies the database has been
/// migrated and is reachable.
/// </summary>
public sealed class StorageHealthCheck : IHealthCheck
{
    private readonly IStorage _storage;

    /// <summary>Creates a storage health check.</summary>
    public StorageHealthCheck(IStorage storage)
    {
        _storage = storage;
    }

    /// <inheritdoc/>
    public string Name => "storage";

    /// <inheritdoc/>
    public async Task<HealthCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        var started = DateTimeOffset.UtcNow;

        try
        {
            var migrated = await _storage.IsMigratedAsync(cancellationToken);
            if (!migrated)
            {
                return HealthCheckResult.UnhealthyResult(
                    "storage",
                    "Database schema is not migrated.",
                    ErrorCodes.MigrationFailed);
            }

            var latency = DateTimeOffset.UtcNow - started;
            return HealthCheckResult.HealthyResult(
                "storage",
                "SQLite storage is available and migrated.",
                latency,
                new Dictionary<string, string>
                {
                    ["databasePath"] = _storage.DatabasePath,
                });
        }
        catch (Exception ex)
        {
            return HealthCheckResult.UnhealthyResult(
                "storage",
                $"Storage health check failed: {ex.Message}",
                ErrorCodes.StorageFailed);
        }
    }
}
