using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Skills;

/// <summary>
/// Service for discovering and loading skills from various sources.
/// </summary>
public interface ISkillDiscoveryService
{
    /// <summary>
    /// Discovers all available skills from configured sources.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>A task representing the discovery operation.</returns>
    Task<IEnumerable<ISkillDefinition>> DiscoverSkillsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Discovers skills matching specific capabilities.
    /// </summary>
    /// <param name="capabilities">Required capabilities to match.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>A task representing the discovery operation.</returns>
    Task<IEnumerable<ISkillDefinition>> DiscoverSkillsByCapabilityAsync(
        IEnumerable<string> capabilities,
        CancellationToken cancellationToken);

    /// <summary>
    /// Loads a skill definition from a specific source path.
    /// </summary>
    /// <param name="sourcePath">Path to the skill source.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>A task representing the loaded skill definition.</returns>
    Task<ISkillDefinition> LoadSkillDefinitionAsync(string sourcePath, CancellationToken cancellationToken);
}

/// <summary>
/// Represents the discovery source for skills.
/// </summary>
public class SkillDiscoverySource
{
    /// <summary>
    /// Gets or sets the type of discovery source (e.g., "assembly", "directory", "manifest").
    /// </summary>
    public string SourceType { get; set; }

    /// <summary>
    /// Gets or sets the path or location of the discovery source.
    /// </summary>
    public string SourcePath { get; set; }

    /// <summary>
    /// Gets or sets whether this source is enabled.
    /// </summary>
    public bool IsEnabled { get; set; }
}