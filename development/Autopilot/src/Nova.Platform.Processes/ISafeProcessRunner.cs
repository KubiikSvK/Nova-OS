namespace Nova.Platform.Processes;

/// <summary>
/// Safe child-process runner. Launches processes using an explicit argument list
/// (no shell concatenation), drains stdout/stderr asynchronously, enforces
/// timeout and cancellation, and terminates process trees via Windows Job Objects.
/// </summary>
public interface ISafeProcessRunner
{
    /// <summary>
    /// Runs <paramref name="executable"/> with <paramref name="arguments"/> under
    /// <paramref name="policy"/>, capturing output and returning a structured result.
    /// </summary>
    /// <param name="executable">Full path to the executable.</param>
    /// <param name="arguments">Argument list (each element is a separate argument).</param>
    /// <param name="policy">Execution policy.</param>
    /// <param name="cancellationToken">Token to cancel the run.</param>
    Task<ProcessResult> RunAsync(
        string executable,
        IReadOnlyList<string> arguments,
        ProcessExecutionPolicy policy,
        CancellationToken cancellationToken = default);
}
