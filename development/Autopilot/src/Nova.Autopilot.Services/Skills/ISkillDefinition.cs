using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Skills;

/// <summary>
/// Represents metadata and configuration for a skill.
/// </summary>
public interface ISkillDefinition
{
    /// <summary>
    /// Unique identifier for the skill.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Human-readable name of the skill.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Description of what the skill does.
    /// </summary>
    string Description { get; }

    /// <summary>
    /// Version of the skill implementation.
    /// </summary>
    string Version { get; }

    /// <summary>
    /// Required input parameters for the skill.
    /// </summary>
    Dictionary<string, SkillParameter> InputParameters { get; }

    /// <summary>
    /// Optional output parameters that may be returned.
    /// </summary>
    Dictionary<string, SkillParameter> OutputParameters { get; }

    /// <summary>
    /// List of required capabilities the skill provides.
    /// </summary>
    IEnumerable<string> Capabilities { get; }

    /// <summary>
    /// List of required dependencies for the skill.
    /// </summary>
    IEnumerable<string> Dependencies { get; }

    /// <summary>
    /// Indicates if the skill is currently enabled.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Last update timestamp for the skill.
    /// </summary>
    DateTime LastUpdated { get; }
}

/// <summary>
/// Represents a parameter definition for skill input/output.
/// </summary>
public class SkillParameter
{
    /// <summary>
    /// Name of the parameter.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Type of the parameter (e.g., string, integer, boolean).
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    /// Description of the parameter.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Whether the parameter is required.
    /// </summary>
    public bool IsRequired { get; set; }

    /// <summary>
    /// Default value for the parameter.
    /// </summary>
    public object? DefaultValue { get; set; }
}

/// <summary>
/// Represents a capability provided by a skill.
/// </summary>
public class SkillCapability
{
    /// <summary>
    /// Name of the capability.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Description of the capability.
    /// </summary>
    public string Description { get; set; }
}