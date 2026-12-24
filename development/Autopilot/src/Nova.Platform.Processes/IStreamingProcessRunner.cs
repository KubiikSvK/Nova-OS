namespace Nova.Platform.Processes;

/// <summary>
/// Process runner that streams output to an optional sink while capturing the
/// full output for the result. Extends <see cref="ISafeProcessRunner"/> with a
/// live-output overload.
/// </summary>
public interface IStreamingProcessRunner : ISafeProcessRunner
{
    /// <summary>
    /// Runs a process, forwarding each output chunk to <paramref name="sink"/>
    /// (when provided) as it is produced, and returns the full captured output
    /// together with the exit outcome. On timeout or cancellation the returned
    /// result contains the partial output captured so far and is flagged
    /// <see cref="ProcessResult.TimedOut"/> or <see cref="ProcessResult.Cancelled"/>.
    /// The process tree is terminated on timeout or cancellation.
    /// </summary>
    Task<ProcessResult> RunAsync(
        string executable,
        IReadOnlyList<string> arguments,
        ProcessExecutionPolicy policy,
        IProcessOutputSink? sink,
        CancellationToken cancellationToken = default);
}