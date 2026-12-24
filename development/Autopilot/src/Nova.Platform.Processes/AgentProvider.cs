namespace Nova.Platform.Processes;

/// <summary>
/// Provider identifiers used by <see cref="IAgentRunner"/> implementations.
/// Values are stable, persisted, and must not be renamed.
/// </summary>
public static class AgentProviderId
{
    /// <summary>Anthropic Claude Code CLI (`claude`).</summary>
    public const string ClaudeCode = "claude-code";

    /// <summary>OpenAI Codex CLI (`codex exec`).</summary>
    public const string Codex = "codex";
}

/// <summary>
/// Immutable description of a provider: id, observed version and optional display
/// name. Version must come from a probe of the installed CLI, never be assumed.
/// </summary>
public sealed record AgentProvider(string Id, string Version, string? DisplayName = null)
{
    /// <summary>True when <paramref name="id"/> is a known provider identifier.</summary>
    public bool IsKnown => AgentProviderValidator.IsValid(Id);

    /// <summary>Creates a provider descriptor from an id and version.</summary>
    public static AgentProvider From(string id, string version, string? displayName = null)
        => new(id, version, displayName);
}

/// <summary>Validation helpers for provider identifiers.</summary>
public static class AgentProviderValidator
{
    /// <summary>True when <paramref name="id"/> is a known provider id.</summary>
    public static bool IsValid(string? id)
        => id is not null && (id == AgentProviderId.ClaudeCode || id == AgentProviderId.Codex);
}