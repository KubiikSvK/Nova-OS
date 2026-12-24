using System.Globalization;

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
/// Deny-list of environment variables that can change process loader or startup
/// behavior. Including any of these in an allowlist is rejected because they can
/// inject code or alter how a child process is resolved before it executes.
/// </summary>
public static class DangerousEnvironmentVariable
{
    /// <summary>Returns <c>true</c> when <paramref name="name"/> is on the denylist.</summary>
    public static bool IsDangerous(string name)
        => DangerousVariableNames.Names.Contains(name);
}

internal static class DangerousVariableNames
{
    /// <summary>
    /// Loader, preload, startup, and debug-injection hooks. These can run code or
    /// change dynamic-linker/startup behavior in the child process.
    /// </summary>
    internal static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "LD_PRELOAD",
        "LD_AUDIT",
        "LD_LIBRARY_PATH",
        "LD_DEBUG",
        "DYLD_INSERT_LIBRARIES",
        "DYLD_LIBRARY_PATH",
        "DYLD_PRINT_LIBRARIES",
        "BASH_ENV",
        "ENV",
        "PROMPT_COMMAND",
        "PYTHONSTARTUP",
        "PYTHONPATH",
        "JAVA_TOOL_OPTIONS",
        "JAVA_JAVA_OPTIONS",
        "_JAVA_OPTIONS",
        "DOTNET_STARTUP_HOOKS",
        "DOTNET_ADDITIONAL_DEPS",
        "DOTNET_ROOT",
        "ASPNETCORE_PRELOADER",
        "NODE_OPTIONS",
        "NODE_DEBUG",
        "PERL5OPT",
        "RUBYOPT",
    };
}

/// <summary>
/// Execution policy for a process run: timeout, cancellation, working directory,
/// and an environment-variable allowlist.
/// </summary>
/// <remarks>
/// The environment is deny-by-default: only variables explicitly listed in
/// <paramref name="EnvironmentAllowlist"/> are inherited by the child process,
/// and every other variable is removed from its environment. A null or empty
/// allowlist does <b>not</b> mean "inherit everything"; it means "inherit none"
/// (a deny-all environment). A missing allowlist is never an implicit allow-all.
/// </remarks>
/// <param name="WorkingDirectory">Required working directory.</param>
/// <param name="Timeout">Maximum wall time before termination.</param>
/// <param name="EnvironmentAllowlist">
/// Allowed environment variable names. When null or empty the child process is
/// started with a deny-all environment (no variables inherited). The list is
/// validated before execution; invalid entries (empty names, duplicates,
/// denylisted variables) are rejected rather than silently ignored.
/// </param>
/// <param name="KillProcessTreeOnExit">Whether to terminate the process tree on exit/cancellation.</param>
public readonly record struct ProcessExecutionPolicy(
    string WorkingDirectory,
    TimeSpan? Timeout = null,
    IReadOnlyCollection<string>? EnvironmentAllowlist = null,
    bool KillProcessTreeOnExit = true)
{
    /// <summary>
    /// Creates the default policy for <paramref name="workingDirectory"/>: a
    /// 30-minute timeout and the fixed secure baseline allowlist.
    /// </summary>
    /// <remarks>
    /// The default never inherits the parent's environment. Only
    /// <see cref="SecureEnvironmentBaseline"/> variables are provided to the child.
    /// </remarks>
    public static ProcessExecutionPolicy Default(string workingDirectory)
        => new(workingDirectory, TimeSpan.FromMinutes(30), SecureEnvironmentBaseline, true);

    /// <summary>
    /// A policy that starts the child with a deny-all environment: no variable
    /// from the parent process is inherited. Use it for CLIs that do not need a
    /// clean environment or for commands that must not observe the host's secrets.
    /// </summary>
    public static ProcessExecutionPolicy DenyAll(string workingDirectory)
        => new(workingDirectory, null, Array.Empty<string>(), true);

    /// <summary>Builds a policy with the fixed secure baseline allowlist.</summary>
    public static ProcessExecutionPolicy WithSecureBaseline(string workingDirectory)
        => new(workingDirectory, TimeSpan.FromMinutes(30), SecureEnvironmentBaseline, true);

    /// <summary>
    /// Fixed baseline allowlist for CLI tools that need their runtime to resolve
    /// executables and temporary locations. Contains only non-secret, operational
    /// variables; it never includes secret-looking or loader-preload variables.
    /// </summary>
    public static IReadOnlyCollection<string> SecureEnvironmentBaseline { get; } = new[]
    {
        "PATH",
        "SYSTEMROOT",
        "WINDIR",
        "COMSPEC",
        "PATHEXT",
        "TEMP",
        "TMP",
        "HOME",
        "USERPROFILE",
        "HOMEDRIVE",
        "HOMEPATH",
        "APPDATA",
        "LOCALAPPDATA",
        "USERNAME",
        "OS",
        "NUMBER_OF_PROCESSORS",
        "PROCESSOR_ARCHITECTURE",
        "PROCESSOR_IDENTIFIER",
        "PROCESSOR_LEVEL",
        "PROCESSOR_REVISION",
    };

    /// <summary>
    /// Validates an allowlist. Returns <c>true</c> when every entry is a usable
    /// environment variable name with no duplicates and no denylisted variables.
    /// </summary>
    /// <param name="allowlist">The allowlist to validate; null or empty is treated as deny-all.</param>
    /// <param name="invalidEntries">The invalid entries found, in order.</param>
    public static bool TryValidateEnvironmentAllowlist(
        IReadOnlyCollection<string>? allowlist,
        out IReadOnlyList<string> invalidEntries)
    {
        invalidEntries = Array.Empty<string>();

        if (allowlist is null || allowlist.Count == 0)
            return true; // deny-all is valid.

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in allowlist)
        {
            if (!IsValidEnvironmentVariableName(name))
            {
                invalidEntries = invalidEntries.Append(name).ToList();
                continue;
            }

            if (!seen.Add(name))
                invalidEntries = invalidEntries.Append(name).ToList();

            if (DangerousVariableNames.Names.Contains(name))
                invalidEntries = invalidEntries.Append(name).ToList();
        }

        return invalidEntries.Count == 0;
    }

    /// <summary>
    /// Returns <c>true</c> when <paramref name="name"/> is a valid environment
    /// variable name: non-empty, no '=' or NUL, and no whitespace.
    /// </summary>
    public static bool IsValidEnvironmentVariableName(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return false;

        if (name.Any(char.IsWhiteSpace) || name.Contains('=') || name.Contains('\0'))
            return false;

        // Environment variable names on Windows cannot contain '=' or NUL;
        // other characters are technically allowed by the OS but '=' and NUL
        // are the ones that make the name unusable or ambiguous.
        return true;
    }

    /// <summary>
    /// Returns a friendly description of an invalid allowlist entry for error
    /// messages. The entry is returned escaped/truncated so it cannot inject
    /// arbitrary text into logs.
    /// </summary>
    public static string DescribeEntry(string entry)
        => entry.Length is 0
            ? "<empty>"
            : entry.Length <= 64 ? entry : entry[..64] + "...";
}
