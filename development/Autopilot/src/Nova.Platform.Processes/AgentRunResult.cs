namespace Nova.Platform.Processes;

/// <summary>
/// Normalized, provider-independent result of an agent run.
/// </summary>
/// <param name="RunId">Stable run identifier for correlation and history.</param>
/// <param name="ProviderId">Provider that produced the run.</param>
/// <param name="Executable">Resolved executable path.</param>
/// <param name="Arguments">Canonical argument list that was executed.</param>
/// <param name="WorkingDirectory">Working directory used.</param>
/// <param name="ExitCode">Process exit code.</param>
/// <param name="StandardOutput">Full captured standard output.</param>
/// <param name="StandardError">Full captured standard error.</param>
/// <param name="StartedUtc">UTC start time.</param>
/// <param name="ExitedUtc">UTC exit time.</param>
/// <param name="Duration">Elapsed wall-clock time.</param>
/// <param name="TimedOut">True when the run was terminated by its timeout.</param>
/// <param name="Cancelled">True when the caller cancelled the run.</param>
/// <param name="ErrorCode">Platform error code when the run failed.</param>
/// <param name="ErrorMessage">Human-readable error message, if any.</param>
public sealed record AgentRunResult(
    string RunId,
    string ProviderId,
    string Executable,
    IReadOnlyList<string> Arguments,
    string WorkingDirectory,
    int ExitCode,
    string StandardOutput,
    string StandardError,
    DateTimeOffset StartedUtc,
    DateTimeOffset ExitedUtc,
    TimeSpan Duration,
    bool TimedOut,
    bool Cancelled,
    string? ErrorCode,
    string? ErrorMessage)
{
    /// <summary>True when the agent exited with code 0 and was not timed out or cancelled.</summary>
    public bool Succeeded => ExitCode == 0 && !TimedOut && !Cancelled;

    /// <summary>Captured output from stdout followed by stderr, useful for generic logging.</summary>
    public string CombinedOutput => StandardOutput + StandardError;

    /// <summary>Creates a failed result when configuration cannot be resolved.</summary>
    public static AgentRunResult FromFailure(
        string errorCode,
        string message,
        string providerId,
        string executable,
        IReadOnlyList<string>? arguments,
        string workingDirectory,
        DateTimeOffset? startedUtc = null)
        => new(
            Guid.NewGuid().ToString("N"),
            providerId,
            executable,
            arguments ?? Array.Empty<string>(),
            workingDirectory,
            -1,
            string.Empty,
            string.Empty,
            startedUtc ?? DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            TimeSpan.Zero,
            false,
            false,
            errorCode,
            message);

    /// <summary>Creates a result from a low-level process execution result.</summary>
    public static AgentRunResult FromProcess(
        string providerId,
        AgentLaunch launch,
        ProcessResult processResult)
        => new(
            Guid.NewGuid().ToString("N"),
            providerId,
            processResult.Executable,
            processResult.Arguments,
            processResult.WorkingDirectory,
            processResult.ExitCode,
            processResult.StandardOutput,
            processResult.StandardError,
            processResult.StartedUtc,
            processResult.ExitedUtc,
            processResult.Duration,
            processResult.TimedOut,
            processResult.Cancelled,
            processResult.ErrorCode,
            processResult.ErrorMessage);
}

/// <summary>
/// Capabilities discovered for an agent provider by a safe read-only probe.
/// Values must come from the installed CLI version or configuration; unknown
/// fields are null and must not be assumed.
/// </summary>
public sealed record AgentCapabilities(
    string ProviderId,
    string? Version,
    bool SupportsStreamJson = false,
    bool SupportsStructuredOutput = false,
    IReadOnlyList<string>? SupportedOutputModes = null,
    DateTimeOffset ProbedUtc = default,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    /// <summary>True when the probe completed and produced a version.</summary>
    public bool Available => ErrorCode is null;
}
