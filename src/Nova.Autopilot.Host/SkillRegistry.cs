namespace Nova.Autopilot.Host;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nova.Platform.Contracts;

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

    /// <summary>
    /// Creates a new skill registry using the provided storage instance.
    /// </summary>
    /// <param name="storage">The SQLite storage backing the registry.</param>
    public SkillRegistry(IStorage storage)
    {
        _storage = storage;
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
                return Result.Failure(SkillErrorCodes.InvalidArgument,
                    "Skill name cannot be empty.");

            if (metadata.Name.Length > 128)
                return Result.Failure(SkillErrorCodes.InvalidArgument,
                    $"Skill name '{metadata.Name}' exceeds 128 characters.");

            var record = new SkillRecord
            {
                SkillId = Guid.NewGuid().ToString("N"),
                Name = metadata.Name,
                Description = metadata.Description,
                Version = metadata.Version,
                Compatibility = metadata.Compatibility,
                Safety = metadata.Safety,
                Maintainability = metadata.Maintainability,
                Keywords = string.Join(",", metadata.Keywords),
                Approved = approved,
                CreatedUtc = DateTimeOffset.UtcNow,
                UpdatedUtc = DateTimeOffset.UtcNow,
            };

            var result = await _storage.CreateAsync(TableName, record, cancellationToken);
            if (result.IsFailure)
                return Result.Failure(SkillErrorCodes.RegistryFailed,
                    $"Failed to register skill '{metadata.Name}': {result.Message}");

            return Result.Success();
        }
        catch (System.Exception ex)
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
                return Result.Failure(SkillErrorCodes.InvalidArgument,
                    "Skill name cannot be empty.");

            var skill = await _storage.ListAsync(TableName, cancellationToken)
                .ContinueWith(t => t.Result.FirstOrDefault(r => r.Name == name));

            if (skill == null)
                return Result.Failure(SkillErrorCodes.NotFound,
                    $"Skill '{name}' not found in registry.");

            var result = await _storage.DeleteAsync(TableName, skill.SkillId!, cancellationToken);
            if (result.IsFailure)
                return Result.Failure(SkillErrorCodes.RegistryFailed,
                    $"Failed to unregister skill '{name}': {result.Message}");

            return Result.Success();
        }
        catch (System.Exception ex)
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
    public async Task<Result<IReadOnlyList<SkillRecord>>> ListAsync(
        bool approvedOnly = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var all = await _storage.ListAsync(TableName, cancellationToken);

            if (all.IsFailure)
                return Result<IReadOnlyList<SkillRecord>>.Failure(SkillErrorCodes.RegistryFailed,
                    all.Message);

            var query = approvedOnly
                ? all.Value.Where(r => r.Approved)
                : all.Value;

            return Result<IReadOnlyList<SkillRecord>>.Success(
                query.OrderBy(r => r.Name, System.StringComparer.OrdinalIgnoreCase).ToList());
        }
        catch (System.Exception ex)
        {
            return Result<IReadOnlyList<SkillRecord>>.Failure(SkillErrorCodes.RegistryFailed,
                $"Failed to list skills: {ex.Message}");
        }
    }

    /// <summary>
    /// Finds a skill by its exact name.
    /// </summary>
    /// <param name="name">The skill name to look up.</param>
    /// <param name="cancellationToken">Cancellation token for the async operation.</param>
    /// <returns>A result containing the skill record or an error.</returns>
    public async Task<Result<SkillRecord?>> FindByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(name))
                return Result<SkillRecord?>.Failure(SkillErrorCodes.InvalidArgument,
                    "Skill name cannot be empty.");

            var all = await _storage.ListAsync(TableName, cancellationToken);

            if (all.IsFailure)
                return Result<SkillRecord?>.Failure(SkillErrorCodes.RegistryFailed,
                    all.Message);

            var match = all.Value.FirstOrDefault(r => r.Name == name);

            return Result<SkillRecord?>.Success(match);
        }
        catch (System.Exception ex)
        {
            return Result<SkillRecord?>.Failure(SkillErrorCodes.RegistryFailed,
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
                return Result.Failure(SkillErrorCodes.InvalidArgument,
                    "Skill name cannot be empty.");

            var skillResult = await FindByNameAsync(name, cancellationToken);
            if (skillResult.IsFailure)
                return skillResult;

            var skill = skillResult.Value;
            if (skill == null)
                return Result.Failure(SkillErrorCodes.NotFound,
                    $"Skill '{name}' not found in registry.");

            skill.Approved = !skill.Approved;
            skill.UpdatedUtc = DateTimeOffset.UtcNow;

            var result = await _storage.UpdateAsync(TableName, skill, cancellationToken);
            if (result.IsFailure)
                return Result.Failure(SkillErrorCodes.RegistryFailed,
                    $"Failed to toggle approval for skill '{name}': {result.Message}");

            return Result.Success();
        }
        catch (System.Exception ex)
        {
            return Result.Failure(SkillErrorCodes.RegistryFailed,
                $"Unexpected error toggling approval for skill '{name}': {ex.Message}");
        }
    }

    /// <summary>
    /// Record schema for the skill registry SQLite table.
    /// </summary>
    public sealed class SkillRecord
    {
        /// <summary>The unique identifier for the skill record.</summary>
        public string SkillId { get; set; } = string.Empty;

        /// <summary>The skill's unique name/identifier.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Human-readable description of the skill.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Version or commit hash identifying the skill version.</summary>
        public string Version { get; set; } = string.Empty;

        /// <summary>Platform or framework compatibility constraints.</summary>
        public string Compatibility { get; set; } = string.Empty;

        /// <summary>Safety classification (e.g. "trusted", "sandboxed", "untrusted").</summary>
        public string Safety { get; set; } = string.Empty;

        /// <summary>Maintainability hint (e.g. "active", "unmaintained", "deprecated").</summary>
        public string Maintainability { get; set; } = string.Empty;

        /// <summary>Comma-separated keywords for matching.</summary>
        public string Keywords { get; set; } = string.Empty;

        /// <summary>True when the skill has been explicitly approved.</summary>
        public bool Approved { get; set; }

        /// <summary>UTC timestamp when the record was created.</summary>
        public DateTimeOffset CreatedUtc { get; set; }

        /// <summary>UTC timestamp when the record was last updated.</summary>
        public DateTimeOffset UpdatedUtc { get; set; }
    }
}