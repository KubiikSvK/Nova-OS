using System;
using System.Collections.Generic;
using System.Linq;

namespace Nova.Autopilot.Services.Skills;

/// <summary>
/// Default implementation of <see cref="ISkillDefinition"/>.
/// </summary>
public class SkillDefinition : ISkillDefinition
{
    /// <inheritdoc/>
    public string Id { get; }

    /// <inheritdoc/>
    public string Name { get; }

    /// <inheritdoc/>
    public string Description { get; }

    /// <inheritdoc/>
    public string Version { get; }

    /// <inheritdoc/>
    public Dictionary<string, SkillParameter> InputParameters { get; }

    /// <inheritdoc/>
    public Dictionary<string, SkillParameter> OutputParameters { get; }

    /// <inheritdoc/>
    public IEnumerable<string> Capabilities { get; }

    /// <inheritdoc/>
    public IEnumerable<string> Dependencies { get; }

    /// <inheritdoc/>
    public bool IsEnabled { get; }

    /// <inheritdoc/>
    public DateTime LastUpdated { get; }

    /// <summary>
    /// Creates a new <see cref="SkillDefinition"/> with the specified metadata.
    /// </summary>
    /// <param name="id">Unique identifier for the skill.</param>
    /// <param name="name">Human-readable name of the skill.</param>
    /// <param name="description">Description of what the skill does.</param>
    /// <param name="version">Version of the skill implementation.</param>
    /// <param name="inputParameters">Required input parameters for the skill.</param>
    /// <param name="outputParameters">Optional output parameters that may be returned.</param>
    /// <param name="capabilities">List of required capabilities the skill provides.</param>
    /// <param name="dependencies">List of required dependencies for the skill.</param>
    /// <param name="isEnabled">Indicates if the skill is currently enabled.</param>
    /// <param name="lastUpdated">Last update timestamp for the skill.</param>
    public SkillDefinition(
        string id,
        string name,
        string description,
        string version,
        Dictionary<string, SkillParameter> inputParameters,
        Dictionary<string, SkillParameter> outputParameters,
        IEnumerable<string> capabilities,
        IEnumerable<string> dependencies,
        bool isEnabled,
        DateTime lastUpdated)
    {
        Id = id;
        Name = name;
        Description = description;
        Version = version;
        InputParameters = inputParameters ?? new Dictionary<string, SkillParameter>();
        OutputParameters = outputParameters ?? new Dictionary<string, SkillParameter>();
        Capabilities = capabilities ?? Enumerable.Empty<string>();
        Dependencies = dependencies ?? Enumerable.Empty<string>();
        IsEnabled = isEnabled;
        LastUpdated = lastUpdated;
    }
}