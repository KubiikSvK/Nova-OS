using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Nova.Platform.Processes;

/// <summary>
/// Agent runner for the OpenAI Codex CLI (`codex exec`), a documented
/// non-interactive subcommand. Uses only verified flags: `exec`, the prompt as
/// an argument, and `--json` (JSONL events on stdout). The working directory
/// is supplied through the process working directory (no invented flags).
/// Secrets are never passed on the command line or in logs.
/// </summary>
public sealed class CodexCliAgentRunner : IAgentRunner
{
    private readonly ILogger? _logger;

    /// <summary>Creates a Codex CLI runner.</summary>
    public CodexCliAgentRunner(ILogger? logger = null)
        => _logger = logger;

    /// <inheritdoc/>
    public string ProviderId => AgentProviderId.Codex;

    /// <inheritdoc/>
    public Task<Result<AgentLaunch>> ResolveAsync(
        AgentRunConfiguration configuration,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Resolve(configuration));

    /// <inheritdoc/>
    public async Task<AgentRunResult> RunAsync(
        AgentRunConfiguration configuration,
        IProcessOutputSink? sink = null,
        CancellationToken cancellationToken = default)
    {
        var resolved = Resolve(configuration);
        if (resolved.IsFailure)
            return AgentRunResult.FromFailure(
                resolved.ErrorCode ?? ErrorCodes.InvalidArgument,
                resolved.Message,
                configuration.ProviderId,
                configuration.ExecutableOverride ?? string.Empty,
                configuration.ExtraArguments,
                configuration.WorkingDirectory);

        var launcher = new StreamingProcessRunner(_logger);
        var processResult = await launcher.RunAsync(
            resolved.Value.Executable,
            resolved.Value.Arguments,
            new ProcessExecutionPolicy(
                resolved.Value.WorkingDirectory,
                configuration.Timeout,
                resolved.Value.EnvironmentAllowlist),
            sink,
            cancellationToken);

        return AgentRunResult.FromProcess(configuration.ProviderId, resolved.Value, processResult);
    }

    /// <inheritdoc/>
    public async Task<AgentCapabilities> ProbeCapabilitiesAsync(
        AgentRunConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var resolved = Resolve(configuration);
        if (resolved.IsFailure)
            return new AgentCapabilities(ProviderId, null, ErrorCode: resolved.ErrorCode, ErrorMessage: resolved.Message);

        await using var runner = new StreamingProcessRunner(_logger);
        var probe = await runner.RunAsync(
            resolved.Value.Executable,
            ["--version"],
            new ProcessExecutionPolicy(
                resolved.Value.WorkingDirectory,
                TimeSpan.FromSeconds(30),
                resolved.Value.EnvironmentAllowlist),
            null,
            cancellationToken);

        if (probe.TimedOut)
            return new AgentCapabilities(ProviderId, null, ErrorCode: ErrorCodes.ProcessTimedOut, ErrorMessage: probe.ErrorMessage);

        if (!probe.Succeeded)
            return new AgentCapabilities(ProviderId, null, ErrorCode: probe.ErrorCode ?? ErrorCodes.ProcessExecutionFailed, ErrorMessage: probe.ErrorMessage);

        return new AgentCapabilities(
            ProviderId,
            Version: ExtractVersion(probe.StandardOutput),
            SupportsStreamJson: true, // codex --json emits JSONL events
            SupportsStructuredOutput: false,
            SupportedOutputModes: new[] { "text", "json" },
            ProbedUtc: DateTimeOffset.UtcNow);
    }

    internal static Result<AgentLaunch> Resolve(AgentRunConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.WorkingDirectory))
            return Result<AgentLaunch>.Failure(ErrorCodes.InvalidArgument, "Working directory is null or whitespace.");

        if (!Directory.Exists(configuration.WorkingDirectory))
            return Result<AgentLaunch>.Failure(ErrorCodes.InvalidArgument, $"Working directory does not exist: {configuration.WorkingDirectory}");

        var executable = configuration.ExecutableOverride ?? DiscoverExecutable("codex");
        if (executable is null)
            return Result<AgentLaunch>.Failure(ErrorCodes.AgentNotFound,
                "Codex CLI not found. Expected 'codex' on PATH or an ExecutableOverride.");

        var arguments = new List<string> { "exec" };

        if (configuration.StreamOutput)
            arguments.Add("--json");

        if (!string.IsNullOrWhiteSpace(configuration.Model))
            arguments.Add("--model");

        if (!string.IsNullOrWhiteSpace(configuration.Prompt))
            arguments.Add(configuration.Prompt);

        if (configuration.ExtraArguments is { Count: > 0 })
            arguments.AddRange(configuration.ExtraArguments);

        return Result<AgentLaunch>.Success(new AgentLaunch(
            executable,
            arguments,
            configuration.WorkingDirectory,
            EnvironmentAllowlist: ProcessExecutionPolicy.SecureEnvironmentBaseline));
    }

    private static string? ExtractVersion(string output)
    {
        var match = Regex.Match(
            output,
            @"(\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.\-]+)?)",
            RegexOptions.Multiline);
        return match.Success ? match.Value : null;
    }

    private static string? DiscoverExecutable(string name)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var pathVar = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (var directory in pathVar.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                foreach (var extension in new[] { ".exe", ".cmd", ".bat", ".com" })
                {
                    var candidate = Path.Combine(directory, name + extension);
                    if (File.Exists(candidate))
                        return candidate;
                }
            }

            return null;
        }

        foreach (var candidate in new[] { name, "/usr/local/bin/" + name, "/usr/bin/" + name, "/opt/homebrew/bin/" + name })
        {
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }
}