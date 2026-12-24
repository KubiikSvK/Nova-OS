using Nova.Platform.Contracts;

namespace Nova.Platform.Processes;

/// <summary>
/// Abstraction over an external coding-agent CLI (for example Claude Code or
/// Codex) that launches it as a child process, streams its output, and enforces
/// timeouts and cancellation.
/// </summary>
/// <remarks>
/// Adapters are intentionally provider-specific at the argument level: each
/// adapter knows the documented CLI flags for its version and must not invent
/// flags. The runtime itself stays provider agnostic.
/// </remarks>
public interface IAgentRunner
{
    /// <summary>Stable identifier of the provider (for example <c>claude-code</c>).</summary>
    string ProviderId { get; }

    /// <summary>
    /// Resolves the agent executable for <paramref name="configuration"/>.
    /// Returns <see cref="ErrorCodes.AgentNotFound"/> when it cannot be found.
    /// </summary>
    Task<Result<AgentLaunch>> ResolveAsync(
        AgentRunConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the agent with <paramref name="configuration"/>, streaming stdout and
    /// stderr, and returns a normalized execution result.
    /// </summary>
    Task<AgentRunResult> RunAsync(
        AgentRunConfiguration configuration,
        IProcessOutputSink? sink = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs a read-only version/help/capability probe without executing a task.
    /// </summary>
    Task<AgentCapabilities> ProbeCapabilitiesAsync(
        AgentRunConfiguration configuration,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Output sink that receives live process output as it is produced. Implementations
/// must be thread-safe and must not block the reader; the runtime forwards output
/// from the process reader tasks.
/// </summary>
public interface IProcessOutputSink
{
    /// <summary>Receives a chunk of standard output.</summary>
    void OnStandardOutput(string chunk, AgentRunContext context);

    /// <summary>Receives a chunk of standard error.</summary>
    void OnStandardError(string chunk, AgentRunContext context);

    /// <summary>Notified when the process exits, before the run result is returned.</summary>
    void OnProcessExited(AgentRunContext context, int exitCode, bool timedOut, bool cancelled);
}

/// <summary>
/// Per-run context passed to output sinks. Immutable except for the correlation id,
/// which is stable for the duration of a run.
/// </summary>
public sealed record AgentRunContext(
    string RunId,
    string ProviderId,
    string WorkspacePath,
    DateTimeOffset StartedUtc);

/// <summary>
/// Fully resolved launch descriptor for an agent: executable plus a canonical
/// argument list. Built by an adapter, consumed by the process runtime.
/// </summary>
public sealed record AgentLaunch(
    string Executable,
    IReadOnlyList<string> Arguments,
    string WorkingDirectory,
    IReadOnlyCollection<string>? EnvironmentAllowlist = null)
{
    /// <summary>Formats the launch as a shell-quotable command line for logging.</summary>
    public string CommandLine => FormatCommandLine(Executable, Arguments);

    private static string FormatCommandLine(string executable, IReadOnlyList<string> arguments)
    {
        var parts = new System.Collections.Generic.List<string> { executable };
        foreach (var arg in arguments)
            parts.Add(arg.Contains(' ') ? $"\"{arg}\"" : arg);
        return string.Join(' ', parts);
    }
}

/// <summary>
/// Configuration for an agent run. Contains only non-secret values: the CLI is
/// launched with the user's existing configuration and secrets are never passed
/// on the command line or in logs.
/// </summary>
public sealed record AgentRunConfiguration(
    string ProviderId,
    string WorkingDirectory,
    string? Prompt = null,
    IReadOnlyList<string>? ExtraArguments = null,
    TimeSpan? Timeout = null,
    bool StreamOutput = true,
    string? ExecutableOverride = null,
    string? Model = null,
    string? AllowedTools = null,
    string? DisallowedTools = null,
    string? EnvironmentAllowlistOverride = null)
{
    public static AgentRunConfiguration Default(string providerId, string workingDirectory)
        => new(providerId, workingDirectory, Timeout: TimeSpan.FromMinutes(45));
}
