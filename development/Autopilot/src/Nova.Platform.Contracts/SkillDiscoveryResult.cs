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
    public IReadOnlyList<SkillMetadata> Matches { get; init; } = Array.Empty<SkillMetadata>();

    /// <summary>Creates an empty discovery result.</summary>
    public SkillDiscoveryResult()
    {
    }

    /// <summary>Creates a discovery result with the given matches and optional error.</summary>
    public SkillDiscoveryResult(IReadOnlyList<SkillMetadata> matches, string? error = null)
    {
        Matches = matches;
        Error = error;
    }
}