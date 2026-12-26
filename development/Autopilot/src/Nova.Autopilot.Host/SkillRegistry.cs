using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nova.Platform.Contracts;
using Nova.Autopilot.Storage;

namespace Nova.Autopilot.Host;

/// <summary>
/// Persistent catalog of discovered and registered skills backed by the
/// same SQLite store used for tasks and execution history. Supports
/// CRUD operations, approval tracking, and version-aware queries.
/// </summary>
public sealed class SkillRegistry
{
    private readonly IStorage _storage;

    /// <summary>The table name for skill records in the SQLite database.</summary>
    public const string TableName = "skill_registry";

    /// <summary>The maximum length of a skill name.</summary>
    public const int MaxSkillNameLength = 128;

    /// <summary>
    /// Creates a new skill registry using the provided storage instance.
    /// </summary>
    /// <param name="storage">The SQLite storage backing the registry.</param>
    public SkillRegistry(IStorage storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    /// <summary>
    /// Registers a skill with the given metadata, marking it as approved
    /// if the approval flag is set.
    /// </summary>
    /// <param name="metadata">The skill metadata to register.</param>
    /// <param name="approved">True when the skill should be auto-approved.</param>
    /// <param name="cancellationToken">Cancellation token for the async operation.</param>
    /// <returns>A result indicating success or failure.</returns>
    public async Task<Result> RegisterAsync(
        SkillMetadata metadata,
        bool approved = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validate metadata before persisting.
            if (string.IsNullOrWhiteSpace(metadata.Name))
                return Result.Failure(SkillErrorCodes.InvalidArgument, "Skill name cannot be empty.");

            if (metadata.Name.Length > MaxSkillNameLength)
                return Result.Failure(SkillErrorCodes.InvalidArgument,
                    $"Skill name '{metadata.Name}' exceeds {MaxSkillNameLength} characters.");

            var now = DateTimeOffset.UtcNow;
            var record = new SkillRegistryRecord(
                SkillId: Guid.NewGuid().ToString("N"),
                Name: metadata.Name,
                Description: metadata.Description ?? string.Empty,
                Version: metadata.Version ?? string.Empty,
                Compatibility: metadata.Compatibility ?? string.Empty,
                Safety: metadata.Safety ?? string.Empty,
                Maintainability: metadata.Maintainability ?? string.Empty,
                Keywords: string.Join(",", metadata.Keywords ?? Array.Empty<string>()),
                Approved: approved,
                CreatedUtc: now,
                UpdatedUtc: now);

            var result = await _storage.CreateAsync(record, cancellationToken);
            if (result.IsFailure)
                return Result.Failure(SkillErrorCodes.RegistryFailed,
                    $"Failed to register skill '{metadata.Name}': {result.Message}");

            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(SkillErrorCodes.RegistryFailed,
                $"Unexpected error registering skill '{metadata.Name}': {ex.Message}");
        }
    }

    /// <summary>
    /// Unregisters (removes) a skill by its name. If multiple skills share
    /// the same name, the first one found is removed.
    /// </summary>
    /// <param name="name">The skill name to remove.</param>
    /// <param name="cancellationToken">Cancellation token for the async operation.</param>
    /// <returns>A result indicating success or failure.</returns>
    public async Task<Result> UnregisterAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result.Failure(SkillErrorCodes.InvalidArgument, "Skill name cannot be empty.");

            var skillResult = await FindByNameAsync(name, cancellationToken);
            if (skillResult.IsFailure)
                return Result.Failure(skillResult.ErrorCode, skillResult.Message);

            var skillOpt = skillResult.Value;
            if (skillOpt is null)
                return Result.Failure(SkillErrorCodes.NotFound, $"Skill '{name}' not found in registry.");

            var skill = skillOpt.Value;
            var result = await _storage.DeleteAsync(skill.SkillId, cancellationToken);
            if (result.IsFailure)
                return Result.Failure(SkillErrorCodes.RegistryFailed,
                    $"Failed to unregister skill '{name}': {result.Message}");

            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(SkillErrorCodes.RegistryFailed,
                $"Unexpected error unregistering skill '{name}': {ex.Message}");
        }
    }

    /// <summary>
    /// Lists all registered skills, optionally filtered by approval status.
    /// </summary>
    /// <param name="approvedOnly">True when only approved skills should be returned.</param>
    /// <param name="cancellationToken">Cancellation token for the async operation.</param>
    /// <returns>A result containing the list of skills or an error.</returns>
    public async Task<Result<IReadOnlyList<SkillRegistryRecord>>> ListAsync(
        bool approvedOnly = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var all = await _storage.ListAsync(cancellationToken);
            if (all.IsFailure)
                return Result<IReadOnlyList<SkillRegistryRecord>>.Failure(all.ErrorCode, all.Message);

            var query = approvedOnly
                ? all.Value.Where(r => r.Approved)
                : all.Value;

            return Result<IReadOnlyList<SkillRegistryRecord>>.Success(
                query.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList());
        }
        catch (Exception ex)
        {
            return Result<IReadOnlyList<SkillRegistryRecord>>.Failure(SkillErrorCodes.RegistryFailed,
                $"Failed to list skills: {ex.Message}");
        }
    }

    /// <summary>
    /// Finds a skill by its exact name.
    /// </summary>
    /// <param name="name">The skill name to look up.</param>
    /// <param name="cancellationToken">Cancellation token for the async operation.</param>
    /// <returns>A result containing the skill record or an error.</returns>
    public async Task<Result<SkillRegistryRecord?>> FindByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result<SkillRegistryRecord?>.Failure(SkillErrorCodes.InvalidArgument, "Skill name cannot be empty.");

            var all = await _storage.ListAsync(cancellationToken);
            if (all.IsFailure)
                return Result<SkillRegistryRecord?>.Failure(all.ErrorCode, all.Message);

            var match = all.Value.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.Ordinal));

            return Result<SkillRegistryRecord?>.Success(match);
        }
        catch (Exception ex)
        {
            return Result<SkillRegistryRecord?>.Failure(SkillErrorCodes.RegistryFailed,
                $"Failed to find skill '{name}': {ex.Message}");
        }
    }

    /// <summary>
    /// Toggles the approval status of a skill.
    /// </summary>
    /// <param name="name">The skill name to toggle.</param>
    /// <param name="cancellationToken">Cancellation token for the async operation.</param>
    /// <returns>A result indicating success or failure.</returns>
    public async Task<Result> ToggleApprovalAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result.Failure(SkillErrorCodes.InvalidArgument, "Skill name cannot be empty.");

            var skillResult = await FindByNameAsync(name, cancellationToken);
            if (skillResult.IsFailure)
                return Result.Failure(skillResult.ErrorCode, skillResult.Message);

            if (skillResult.Value is null)
                return Result.Failure(SkillErrorCodes.NotFound, $"Skill '{name}' not found in registry.");

            var skill = skillResult.Value.Value;
            var updated = skill.WithApproval(!skill.Approved);
            var result = await _storage.UpdateAsync(updated, cancellationToken);
            if (result.IsFailure)
                return Result.Failure(SkillErrorCodes.RegistryFailed,
                    $"Failed to toggle approval for skill '{name}': {result.Message}");

            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(SkillErrorCodes.RegistryFailed,
                $"Unexpected error toggling approval for skill '{name}': {ex.Message}");
        }
    }
}