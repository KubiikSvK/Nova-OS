namespace Nova.Autopilot.Host;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Nova.Platform.Contracts;

/// <summary>
/// Operational health endpoints. Responses carry only health status, the storage
/// check name and message — never configuration such as urlPrefix,
/// nonLoopbackBinding, databasePath or rootDirectory.
/// </summary>
public static class HostEndpoints
{
    /// <summary>Maps the <c>/health</c> and <c>/health/ready</c> endpoints.</summary>
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health", async ([FromServices] StorageHealthCheck healthCheck, CancellationToken ct) =>
        {
            var result = await healthCheck.CheckAsync(ct);
            return ResultMapper.ToResult(result.Healthy ? Result.Success() : Result.Failure(result.ErrorCode ?? ErrorCodes.StorageFailed, result.Message),
                () => Results.Ok(new { status = "healthy", check = result.Name, message = result.Message }));
        })
        .WithName("GetHealth")
        .WithTags("Health");

        endpoints.MapGet("/health/ready", async ([FromServices] StorageHealthCheck healthCheck, CancellationToken ct) =>
        {
            var result = await healthCheck.CheckAsync(ct);
            return ResultMapper.ToResult(result.Healthy ? Result.Success() : Result.Failure(result.ErrorCode ?? ErrorCodes.StorageFailed, result.Message),
                () => Results.Ok(new { status = "ready", check = result.Name, message = result.Message }));
        })
        .WithName("GetReady")
        .WithTags("Health");

        return endpoints;
    }
}