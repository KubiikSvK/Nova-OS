namespace Nova.Platform.Processes;

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>
/// Concrete implementation of <see cref="ISafeProcessRunner"/> using Windows Job
/// Objects for process-tree isolation and termination.
/// </summary>
public sealed class SafeProcessRunner : ISafeProcessRunner, IAsyncDisposable
{
    private readonly ILogger? _logger;
    private readonly string _componentName;

    private bool _disposed;

    /// <summary>Creates a safe process runner.</summary>
    public SafeProcessRunner(ILogger? logger = null, string? componentName = null)
    {
        _logger = logger;
        _componentName = componentName ?? nameof(SafeProcessRunner);
    }

    /// <inheritdoc/>
    public async Task<ProcessResult> RunAsync(
        string executable,
        IReadOnlyList<string> arguments,
        ProcessExecutionPolicy policy,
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

        bool timedOut = false;
        bool cancelled = false;
        var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationTokenSource? timeoutCts = null;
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

            // Use ArgumentList — never shell-concatenated command strings.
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

            // Apply environment allowlist: clear, then add only allowed vars from current process.
            // Null or empty allowlist => deny-all environment (no parent vars).
            psi.Environment.Clear();
            foreach (var name in policy.EnvironmentAllowlist ?? Array.Empty<string>())
            {
                var value = Environment.GetEnvironmentVariable(name);
                if (value is not null)
                    psi.Environment[name] = value;
            }

            process = new Process { StartInfo = psi };

            // Start before associating with the Job Object.
            process.Start();

            // Associate the process with a Job Object for process-tree termination.
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                job = new JobObject();
                job.Create();
                job.AssignProcess(process);
            }

            var stdout = new StringBuilder();
            var stderr = new StringBuilder();

            var stdoutTask = ReadStreamAsync(process.StandardOutput, stdout, cts.Token);
            var stderrTask = ReadStreamAsync(process.StandardError, stderr, cts.Token);

            var waitTask = process.WaitForExitAsync(cts.Token);

            timeoutCts = policy.Timeout is { } timeout
                ? new CancellationTokenSource(timeout)
                : null;

            Task timeoutTask = timeoutCts is not null
                ? Task.Delay(policy.Timeout!.Value, timeoutCts.Token)
                : Task.Delay(Timeout.Infinite, cts.Token);

            var completedTask = await Task.WhenAny(waitTask, timeoutTask);

            if (ReferenceEquals(completedTask, timeoutTask))
            {
                timedOut = true;
                cts.Cancel();
            }
            else if (cts.Token.IsCancellationRequested)
            {
                cancelled = true;
            }

            await waitTask;

            await Task.WhenAll(stdoutTask, stderrTask);

            var exited = DateTimeOffset.UtcNow;
            var duration = exited - started;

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
                    ["exitCode"] = process.ExitCode.ToString(),
                    ["durationMs"] = duration.TotalMilliseconds.ToString("F0"),
                    ["timedOut"] = timedOut.ToString(),
                    ["cancelled"] = cancelled.ToString(),
                }));

            return new ProcessResult(
                executable,
                arguments,
                policy.WorkingDirectory,
                process.ExitCode,
                stdout.ToString(),
                stderr.ToString(),
                duration,
                started,
                exited,
                timedOut,
                cancelled,
                timedOut ? ErrorCodes.ProcessTimedOut : cancelled ? ErrorCodes.ProcessCancelled : null,
                timedOut ? $"Process timed out after {policy.Timeout}" : cancelled ? "Process was cancelled." : null);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
            return Fail(ErrorCodes.ProcessCancelled, "Process was cancelled.", started, arguments);
        }
        catch (Exception ex)
        {
            return Fail(ErrorCodes.ProcessExecutionFailed, $"Process execution failed: {ex.Message}", started, arguments);
        }
        finally
        {
            // Ensure process tree termination on cancellation or timeout.
            if ((timedOut || cancelled) && process is not null && !process.HasExited)
            {
                try
                {
                    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && job is not null)
                    {
                        job.Terminate(1);
                    }
                    else
                    {
                        process.Kill();
                    }
                }
                catch
                {
                    // Ignore failures during cleanup termination.
                }
            }

            process?.Dispose();
            job?.Dispose();
            cts.Dispose();
            timeoutCts?.Dispose();
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await Task.CompletedTask;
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

    private static async Task ReadStreamAsync(StreamReader reader, StringBuilder sink, CancellationToken token)
    {
        char[] buffer = new char[4096];
        while (!token.IsCancellationRequested)
        {
            int read = await reader.ReadAsync(buffer, token);
            if (read == 0)
                break;
            sink.Append(buffer, 0, read);
        }
    }
}

/// <summary>
/// Windows Job Object wrapper for process-tree isolation and termination.
/// Assigning a process to a job allows terminating the entire tree (including
/// child processes) when the parent is cancelled or times out.
/// </summary>
internal sealed class JobObject : IDisposable
{
    private const uint JobObjectLimitKillOnJobClose = 0x00002000;

    private IntPtr _handle;
    private bool _disposed;

    public JobObject()
    {
        _handle = CreateJobObject(IntPtr.Zero, null);
        if (_handle == IntPtr.Zero)
            throw new ExternalException("Failed to create job object.", Marshal.GetLastWin32Error());

        var limits = new JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            LimitFlags = JobObjectLimitKillOnJobClose
        };

        var size = Marshal.SizeOf(typeof(JOBOBJECT_BASIC_LIMIT_INFORMATION));
        var infoPtr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(limits, infoPtr, false);
            if (!SetInformationJobObject(_handle, JobObjectInfoClass.BasicLimitInformation, infoPtr, (uint)size))
                throw new ExternalException("Failed to set job object limits.", Marshal.GetLastWin32Error());
        }
        finally
        {
            Marshal.FreeHGlobal(infoPtr);
        }
    }

    public void Create() { }

    public void AssignProcess(Process process)
    {
        if (!AssignProcessToJobObject(_handle, process.Handle))
            throw new ExternalException("Failed to assign process to job object.", Marshal.GetLastWin32Error());
    }

    public void Terminate(uint exitCode)
    {
        if (!TerminateJobObject(_handle, exitCode))
            throw new ExternalException("Failed to terminate job object.", Marshal.GetLastWin32Error());
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_handle != IntPtr.Zero)
        {
            CloseHandle(_handle);
            _handle = IntPtr.Zero;
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string? lpName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(IntPtr hJob, JobObjectInfoClass jobObjectInfoClass,
        IntPtr lpJobObjectInfo, uint cbJobObjectInfoLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateJobObject(IntPtr hJob, uint uExitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    private enum JobObjectInfoClass
    {
        BasicLimitInformation = 2
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public Int64 PerProcessUserTimeLimit;
        public Int64 PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public Int64 Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }
}
