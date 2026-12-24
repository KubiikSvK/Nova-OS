namespace Nova.Platform.Processes;

/// <summary>
/// Structured result of a process execution. Captures the exact command profile
/// and output without any shell concatenation or interpretation.
/// </summary>
/// <param name="Executable">The executable that was launched.</param>
/// <param name="Arguments">The argument list passed to the executable.</param>
/// <param name="WorkingDirectory">The working directory used.</param>
/// <param name="ExitCode">The process exit code.</param>
/// <param name="StandardOutput">Captured standard output.</param>
/// <param name="StandardError">Captured standard error.</param>
/// <param name="Duration">Elapsed wall-clock time.</param>
/// <param name="StartedUtc">UTC start time.</param>
/// <param name="ExitedUtc">UTC exit time.</param>
/// <param name="TimedOut">True when the process was terminated due to timeout.</param>
/// <param name="Cancelled">True when the process was cancelled by the caller.</param>
/// <param name="ErrorCode">Platform error code when execution failed.</param>
/// <param name="ErrorMessage">Human-readable error message, if any.</param>
public readonly record struct ProcessResult(
    string Executable,
    IReadOnlyList<string> Arguments,
    string WorkingDirectory,
    int ExitCode,
    string StandardOutput,
    string StandardError,
    TimeSpan Duration,
    DateTimeOffset StartedUtc,
    DateTimeOffset ExitedUtc,
    bool TimedOut,
    bool Cancelled,
    string? ErrorCode,
    string? ErrorMessage)
{
    /// <summary>True when the process exited with code 0 and was not timed out or cancelled.</summary>
    public bool Succeeded => ExitCode == 0 && !TimedOut && !Cancelled;
}

/// <summary>
/// Execution policy for a process run: timeout, cancellation, working directory,
/// and an environment-variable allowlist.
/// </summary>
/// <param name="WorkingDirectory">Required working directory.</param>
/// <param name="Timeout">Maximum wall time before termination.</param>
/// <param name="EnvironmentAllowlist">Allowed environment variable names (null = all).</param>
/// <param name="KillProcessTreeOnExit">Whether to terminate the process tree on exit/cancellation.</param>
public readonly record struct ProcessExecutionPolicy(
    string WorkingDirectory,
    TimeSpan? Timeout = null,
    IReadOnlyCollection<string>? EnvironmentAllowlist = null,
    bool KillProcessTreeOnExit = true)
{
    public static ProcessExecutionPolicy Default(string workingDirectory)
        => new(workingDirectory, TimeSpan.FromMinutes(30), null, true);
}
