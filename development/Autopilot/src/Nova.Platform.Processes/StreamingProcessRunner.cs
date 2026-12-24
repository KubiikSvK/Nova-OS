namespace Nova.Platform.Processes;

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>
/// Streams a process while forwarding output to an optional
/// <see cref="IProcessOutputSink"/> as it is produced, and always returns the
/// captured output when the process is terminated by timeout or cancellation.
/// Enforces a timeout and cancellation, and terminates the whole process tree
/// on either path.
/// </summary>
public sealed class StreamingProcessRunner : ISafeProcessRunner, IStreamingProcessRunner, IAsyncDisposable
{
    private readonly ILogger? _logger;
    private readonly string _componentName;

    private bool _disposed;

    /// <summary>Creates a streaming process runner.</summary>
    public StreamingProcessRunner(ILogger? logger = null, string? componentName = null)
    {
        _logger = logger;
        _componentName = componentName ?? nameof(StreamingProcessRunner);
    }

    /// <inheritdoc/>
    public Task<ProcessResult> RunAsync(
        string executable,
        IReadOnlyList<string> arguments,
        ProcessExecutionPolicy policy,
        CancellationToken cancellationToken = default)
        => RunAsync(executable, arguments, policy, sink: null, cancellationToken);

    /// <inheritdoc/>
    public async Task<ProcessResult> RunAsync(
        string executable,
        IReadOnlyList<string> arguments,
        ProcessExecutionPolicy policy,
        IProcessOutputSink? sink,
        CancellationToken cancellationToken = default)
    {
        var started = DateTimeOffset.UtcNow;

        if (string.IsNullOrWhiteSpace(executable))
            return Fail(ErrorCodes.InvalidArgument, "Executable path is null or whitespace.", started, arguments);

        if (!File.Exists(executable))
            return Fail(ErrorCodes.AgentNotFound, $"Executable not found: {executable}", started, arguments);

        if (string.IsNullOrWhiteSpace(policy.WorkingDirectory))
            return Fail(ErrorCodes.InvalidArgument, "Working directory is null or whitespace.", started, arguments);

        if (!Directory.Exists(policy.WorkingDirectory))
            return Fail(ErrorCodes.InvalidArgument, $"Working directory does not exist: {policy.WorkingDirectory}", started, arguments);

        var timedOut = false;
        var cancelled = false;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Process? process = null;
        JobObject? job = null;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = policy.WorkingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            // ArgumentList — never a shell-concatenated command string.
            foreach (var arg in arguments)
                psi.ArgumentList.Add(arg);

            // Validate the allowlist before starting: null/empty = deny-all (valid), but
            // invalid entries (empty, non-usable names, duplicates, denylisted
            // loader/preload/startup variables) fail closed.
            if (!ProcessExecutionPolicy.TryValidateEnvironmentAllowlist(policy.EnvironmentAllowlist, out var invalidEntries))
            {
                var described = string.Join(", ", invalidEntries.Select(ProcessExecutionPolicy.DescribeEntry));
                return Fail(ErrorCodes.InvalidArgument,
                    $"Invalid environment allowlist entries: {described}", started, arguments);
            }

            // Environment allowlist: clear, then copy only approved variables.
            // Null or empty allowlist => deny-all environment (no parent vars).
            psi.Environment.Clear();
            foreach (var name in policy.EnvironmentAllowlist ?? Array.Empty<string>())
            {
                var value = Environment.GetEnvironmentVariable(name);
                if (value is not null)
                    psi.Environment[name] = value;
            }

            // Validate non-positive timeout before starting the process.
            if (policy.Timeout is { } timeoutValue && timeoutValue <= TimeSpan.Zero)
            {
                return Fail(ErrorCodes.InvalidArgument, "Process timeout must be positive.", started, arguments);
            }

            process = new Process { StartInfo = psi };

            process.Start();

            // Job Object for process-tree isolation and termination (Windows).
            // Must be assigned after Start() so the process handle is valid.
            // The process may exit between the HasExited check and AssignProcess
            // (e.g. fast --version probes); guard against that race.
            // Policy on assignment failure: we do not silently swallow it. The
            // failure is logged if a logger is available, and the run continues
            // without process-tree isolation. On cancellation or timeout,
            // TerminateTree falls back to Process.Kill(entireProcessTree: true),
            // which provides best-effort tree termination on Windows. This is
            // permitted by the security contract: Job Object hardening is
            // best-effort on Windows, not a hard failure, because the fallback
            // path still terminates the process tree.
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && !process.HasExited)
            {
                try
                {
                    job = new JobObject();
                    job.Create();
                    job.AssignProcess(process);
                }
                catch (Exception ex)
                {
                    // Log the isolation failure; continue without JobObject.
                    _logger?.Log(new LogEvent(
                        DateTimeOffset.UtcNow,
                        "Nova.Platform.Processes",
                        _componentName,
                        Severity.Warning,
                        "JobObjectAssignmentFailed",
                        FormatMessage(executable, arguments),
                        properties: new Dictionary<string, string>
                        {
                            ["executable"] = executable,
                            ["arguments"] = string.Join(" ", arguments),
                            ["reason"] = ex.Message,
                        }));
                    job?.Dispose();
                    job = null;
                }
            }

            var context = new AgentRunContext(
                RunId: Guid.NewGuid().ToString("N"),
                ProviderId: string.Empty,
                WorkspacePath: policy.WorkingDirectory,
                StartedUtc: started);

            var stdout = new StringBuilder();
            var stderr = new StringBuilder();
            var stdoutDrain = DrainAsync(process.StandardOutput, stdout, context, "stdout", cts.Token, sink);
            var stderrDrain = DrainAsync(process.StandardError, stderr, context, "stderr", cts.Token, sink);

            // WaitForExitAsync completes when the process exits; it does not
            // observe cancellation, so the timeout race is explicit.
            var exitTask = process.WaitForExitAsync();

            if (policy.Timeout is not { } configuredTimeout)
            {
                // No timeout configured: wait for exit and drain.
                await exitTask.ConfigureAwait(false);
                await Task.WhenAll(stdoutDrain, stderrDrain).ConfigureAwait(false);
            }
            else
            {
                using var timeoutCtsSource = new CancellationTokenSource(configuredTimeout);
                var timeoutTask = Task.Delay(configuredTimeout, timeoutCtsSource.Token);
                var cancelTask = Task.Delay(-1, cancellationToken);
                var completed = await Task.WhenAny(exitTask, timeoutTask, cancelTask).ConfigureAwait(false);

                if (ReferenceEquals(completed, exitTask))
                {
                    // The process exited first; stop the pending timer.
                    timeoutCtsSource.Cancel();
                    await exitTask.ConfigureAwait(false);
                }
                else
                {
                    // Timeout elapsed or the linked token fired; cancel the
                    // timeout source and terminate the tree.
                    timeoutCtsSource.Cancel();
                    cancelled = cancellationToken.IsCancellationRequested;
                    timedOut = !cancelled;

                    cts.Cancel();
                    TerminateTree(process, job);

                    try
                    {
                        await exitTask.ConfigureAwait(false);
                    }
                    catch (Exception)
                    {
                        // Exit tracking after termination is not required for
                        // the result; partial output is already captured.
                    }
                }

                await Task.WhenAll(stdoutDrain, stderrDrain).ConfigureAwait(false);
            }

            var exited = DateTimeOffset.UtcNow;
            var duration = exited - started;
            var exitCode = process is not null ? process.ExitCode : -1;

            sink?.OnProcessExited(context, exitCode, timedOut, cancelled);

            _logger?.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                "Nova.Platform.Processes",
                _componentName,
                Severity.Information,
                "ProcessExited",
                FormatMessage(executable, arguments),
                properties: new Dictionary<string, string>
                {
                    ["executable"] = executable,
                    ["arguments"] = string.Join(" ", arguments),
                    ["workingDirectory"] = policy.WorkingDirectory,
                    ["exitCode"] = exitCode.ToString(CultureInfo.InvariantCulture),
                    ["durationMs"] = duration.TotalMilliseconds.ToString("F0"),
                    ["timedOut"] = timedOut.ToString(),
                    ["cancelled"] = cancelled.ToString(),
                }));

            return new ProcessResult(
                executable,
                arguments,
                policy.WorkingDirectory,
                exitCode,
                stdout.ToString(),
                stderr.ToString(),
                duration,
                started,
                exited,
                timedOut,
                cancelled,
                timedOut ? ErrorCodes.ProcessTimedOut : cancelled ? ErrorCodes.ProcessCancelled : null,
                timedOut ? $"Process timed out after {policy.Timeout}." : cancelled ? "Process was cancelled." : null);
        }
        catch (OperationCanceledException)
        {
            return Fail(ErrorCodes.ProcessCancelled, "Process was cancelled.", started, arguments);
        }
        catch (Exception ex)
        {
            return Fail(ErrorCodes.ProcessExecutionFailed, $"Process execution failed: {ex.Message}", started, arguments);
        }
        finally
        {
            // Defensive: ensure the tree is terminated on cancellation/timeout.
            if ((timedOut || cancelled) && process is not null && !process.HasExited)
                TerminateTree(process, job);

            process?.Dispose();
            job?.Dispose();
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await Task.CompletedTask;
    }

    private static void TerminateTree(Process process, JobObject? job)
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && job is not null)
                job.Terminate(1);
        }
        catch
        {
            // The process may already be exiting; ignore.
        }

        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch
        {
            // Already exited.
        }
    }

    private static async Task DrainAsync(
        StreamReader reader,
        StringBuilder sink,
        AgentRunContext context,
        string stream,
        CancellationToken token,
        IProcessOutputSink? sinkHandler)
    {
        char[] buffer = new char[4096];
        try
        {
            while (true)
            {
                int read;
                try
                {
                    read = await reader.ReadAsync(buffer, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (read == 0)
                    break;

                var chunk = new string(buffer, 0, read);
                sink.Append(chunk);

                if (stream == "stdout")
                    sinkHandler?.OnStandardOutput(chunk, context);
                else
                    sinkHandler?.OnStandardError(chunk, context);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Broken pipe or encoding error ends the stream; partial output is
            // still returned to the caller.
        }
    }

    private static ProcessResult Fail(string errorCode, string message, DateTimeOffset started, IReadOnlyList<string> arguments)
        => new(string.Empty, arguments, string.Empty, -1, string.Empty, string.Empty, default, started, DateTimeOffset.UtcNow,
            false, false, errorCode, message);

    private static string FormatMessage(string executable, IReadOnlyList<string> arguments)
    {
        var sb = new StringBuilder(executable);
        foreach (var a in arguments)
        {
            sb.Append(' ');
            sb.Append(a.Contains(' ') ? $"\"{a}\"" : a);
        }
        return sb.ToString();
    }
}