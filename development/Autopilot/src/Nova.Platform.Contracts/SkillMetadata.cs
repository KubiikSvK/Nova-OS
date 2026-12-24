namespace Nova.Platform.Contracts;

/// <summary>
/// Metadata parsed from a skill's SKILL.md frontmatter, describing its
/// capabilities and constraints so the engine can evaluate suitability.
/// </summary>
public readonly record struct SkillMetadata
{
    /// <summary>The skill's unique identifier/name.</summary>
    public string Name { get; init; }

    /// <summary>Human-readable description of what the skill does.</summary>
    public string Description { get; init; }

    /// <summary>Semantic version or commit hash identifying the skill version.</summary>
    public string Version { get; init; }

    /// <summary>Platform or framework compatibility constraints.</summary>
    public string Compatibility { get; init; }

    /// <summary>Safety classification (e.g. "trusted", "sandboxed", "untrusted").</summary>
    public string Safety { get; init; }

    /// <summary>Maintainability hint (e.g. "active", "unmaintained", "deprecated").</summary>
    public string Maintainability { get; init; }

    /// <summary>Keywords for matching against task requirements.</summary>
    public IReadOnlyList<string> Keywords { get; init; } = Array.Empty<string>();

    /// <summary>Creates empty metadata.</summary>
    public SkillMetadata()
    {
    }

    /// <summary>Creates metadata from parsed frontmatter values.</summary>
    public SkillMetadata(
        string name,
        string description,
        string version,
        string compatibility,
        string safety,
        string maintainability,
        IReadOnlyList<string> keywords)
    {
        Name = name;
        Description = description;
        Version = version;
        Compatibility = compatibility;
        Safety = safety;
        Maintainability = maintainability;
        Keywords = keywords;
    }

    /// <summary>Empty metadata for unknown/unparsed skills.</summary>
    public static readonly SkillMetadata Empty = new(
        string.Empty,
        string.Empty,
        string.Empty,
        string.Empty,
        string.Empty,
        string.Empty,
        Array.Empty<string>());
}