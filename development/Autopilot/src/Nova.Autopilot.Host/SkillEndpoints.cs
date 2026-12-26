namespace Nova.Autopilot.Host;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;

/// <summary>
/// Minimal API endpoints for the skill registry. Backed by the
/// <c>ISkillRegistryStore</c> implementation (SQLite <c>skill_registry</c> table).
/// Requires <c>ISkillRegistryStore</c> to be resolvable from DI.
/// </summary>
public static class SkillEndpoints
{
    /// <summary>Maps skill endpoints onto the endpoint route builder.</summary>
    public static IEndpointRouteBuilder MapSkillEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/skills")
            .WithTags("Skills");

        group.MapGet("", ListSkills)
            .WithName("ListSkills")
            .Produces<IReadOnlyList<SkillDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapPost("", CreateSkill)
            .WithName("CreateSkill")
            .Produces<SkillDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapPatch("/{skillId}", UpdateSkill)
            .WithName("UpdateSkill")
            .Produces<SkillDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapDelete("/{skillId}", DeleteSkill)
            .WithName("DeleteSkill")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);

        return endpoints;
    }

    private static async Task<IResult> ListSkills(
        IStorage storage,
        InputValidator validator,
        CancellationToken cancellationToken)
    {
        var recordsResult = await storage.ListAsync(cancellationToken);
        if (recordsResult.IsFailure)
        {
            return ResultMapper.ToFailureResult(recordsResult.ErrorCode, recordsResult.Message);
        }
        return Results.Ok(recordsResult.Value.Select(ToDto).ToList());
    }

    private static async Task<IResult> CreateSkill(
        CreateSkillRequest request,
        IStorage storage,
        InputValidator validator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var correlationId = CorrelationId.New();
        var validation = validator.ValidateSkill(request.Name, request.Description, request.Safety);
        if (validation.IsFailure)
        {
            return ResultMapper.ToFailureResult(validation.ErrorCode, validation.Message);
        }

        var now = DateTimeOffset.UtcNow;
        var record = new SkillRegistryRecord(
            SkillId: request.SkillId ?? Guid.NewGuid().ToString("N"),
            Name: request.Name.Trim(),
            Description: request.Description,
            Version: request.Version ?? string.Empty,
            Compatibility: request.Compatibility ?? string.Empty,
            Safety: request.Safety,
            Maintainability: request.Maintainability ?? string.Empty,
            Keywords: request.Keywords ?? string.Empty,
            Approved: request.Approved,
            CreatedUtc: now,
            UpdatedUtc: now);

        var result = await storage.CreateAsync(record, cancellationToken);
        if (result.IsFailure)
        {
            httpContext.Response.Headers["X-Correlation-Id"] = correlationId.Value;
            return ResultMapper.ToFailureResult(result.ErrorCode, result.Message);
        }

        return Results.Created($"/api/skills/{record.SkillId}", ToDto(record));
    }

    private static async Task<IResult> UpdateSkill(
        string skillId,
        UpdateSkillRequest request,
        IStorage storage,
        InputValidator validator,
        CancellationToken cancellationToken)
    {
        var validation = validator.ValidateSkill(request.Name, request.Description, request.Safety);
        if (validation.IsFailure)
        {
            return ResultMapper.ToFailureResult(validation.ErrorCode, validation.Message);
        }

        var record = new SkillRegistryRecord(
            SkillId: skillId,
            Name: request.Name.Trim(),
            Description: request.Description,
            Version: request.Version ?? string.Empty,
            Compatibility: request.Compatibility ?? string.Empty,
            Safety: request.Safety,
            Maintainability: request.Maintainability ?? string.Empty,
            Keywords: request.Keywords ?? string.Empty,
            Approved: request.Approved,
            CreatedUtc: DateTimeOffset.UtcNow,
            UpdatedUtc: DateTimeOffset.UtcNow);

        var result = await storage.UpdateAsync(record, cancellationToken);
        return ResultMapper.ToResult(result, () => Results.Ok(ToDto(record)));
    }

    private static async Task<IResult> DeleteSkill(
        string skillId,
        IStorage storage,
        CancellationToken cancellationToken)
    {
        var result = await storage.DeleteAsync(skillId, cancellationToken);
        return ResultMapper.ToResult(result, () => Results.NoContent());
    }

    private static SkillDto ToDto(SkillRegistryRecord record) => new(
        record.SkillId,
        record.Name,
        record.Description,
        record.Version,
        record.Compatibility,
        record.Safety,
        record.Maintainability,
        record.Keywords,
        record.Approved,
        record.CreatedUtc,
        record.UpdatedUtc);
}

/// <summary>Request to create or update a skill registry entry.</summary>
public record SkillRequest(
    string Name,
    string Description,
    string Safety,
    string? Version = null,
    string? Compatibility = null,
    string? Maintainability = null,
    string? Keywords = null,
    bool Approved = false);

/// <summary>Request body for creating a skill (allows an explicit skill ID).</summary>
public record CreateSkillRequest(string? SkillId, string Name, string Description, string Safety,
    string? Version = null, string? Compatibility = null, string? Maintainability = null,
    string? Keywords = null, bool Approved = false);

/// <summary>Request body for updating a skill.</summary>
public record UpdateSkillRequest(string Name, string Description, string Safety,
    string? Version = null, string? Compatibility = null, string? Maintainability = null,
    string? Keywords = null, bool Approved = false);

/// <summary>Data transfer object for a skill registry record.</summary>
public record SkillDto(
    string SkillId,
    string Name,
    string Description,
    string Version,
    string Compatibility,
    string Safety,
    string Maintainability,
    string Keywords,
    bool Approved,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);