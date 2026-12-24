namespace Nova.Platform.Contracts;

/// <summary>
/// Result of a skill discovery/search operation, containing zero or more
/// matching skills with their parsed metadata.
/// </summary>
public readonly record struct SkillDiscoveryResult
{
    /// <summary>True when at least one skill matched the query.</summary>
    public bool HasMatches => Matches.Count > 0;

    /// <summary>Optional error when discovery itself failed.</summary>
    public string? Error { get; init; }

    /// <summary>Skills that matched the discovery criteria.</summary>
    public IReadOnlyList<SkillMetadata> Matches { get; init; } = ReadOnlyEmpty<string>.Value;
}