using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Nova.Platform.Contracts;

namespace Nova.Platform.Processes;

/// <summary>
/// Agent runner for the Claude Code CLI. Uses only documented flags verified
/// against the installed CLI: -p/--print, --output-format, --permission-mode,
/// --allowedTools/--disallowedTools and --model. Secrets are never passed on
/// the command line or in logs.
/// </summary>
public sealed class ClaudeCodeAgentRunner : IAgentRunner
{
    private readonly ILogger? _logger;

    /// <summary>Creates a Claude Code runner.</summary>
    public ClaudeCodeAgentRunner(ILogger? logger = null)
        => _logger = logger;

    /// <inheritdoc/>
    public string ProviderId => AgentProviderId.ClaudeCode;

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

        return AgentRunResult.FromProcess(
            configuration.ProviderId,
            resolved.Value,
            processResult);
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
            SupportsStreamJson: true,
            SupportsStructuredOutput: false,
            SupportedOutputModes: new[] { "text", "json", "stream-json" },
            ProbedUtc: DateTimeOffset.UtcNow);
    }

    internal static Result<AgentLaunch> Resolve(AgentRunConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.WorkingDirectory))
            return Result<AgentLaunch>.Failure(ErrorCodes.InvalidArgument, "Working directory is null or whitespace.");

        if (!Directory.Exists(configuration.WorkingDirectory))
            return Result<AgentLaunch>.Failure(ErrorCodes.InvalidArgument, $"Working directory does not exist: {configuration.WorkingDirectory}");

        var executable = configuration.ExecutableOverride ?? DiscoverExecutable("claude");
        if (executable is null)
            return Result<AgentLaunch>.Failure(ErrorCodes.AgentNotFound,
                "Claude Code CLI not found. Expected 'claude' on PATH or an ExecutableOverride.");

        var arguments = BuildArguments(configuration);
        return Result<AgentLaunch>.Success(new AgentLaunch(
            executable,
            arguments,
            configuration.WorkingDirectory,
            EnvironmentAllowlist: DefaultEnvironmentAllowlist()));
    }

    private static List<string> BuildArguments(AgentRunConfiguration configuration)
    {
        var arguments = new List<string>();

        // --print: non-interactive, exit after the response.
        arguments.Add("-p");

        if (configuration.StreamOutput)
            arguments.Add("--output-format=stream-json");

        // Permission mode: never default to bypassPermissions.
        arguments.Add("--permission-mode=manual");

        // Tool allowlist/denylist restrict the agent's tool surface.
        if (!string.IsNullOrWhiteSpace(configuration.AllowedTools))
            arguments.Add("--allowedTools");
        else if (!string.IsNullOrWhiteSpace(configuration.DisallowedTools))
            arguments.Add("--disallowedTools");

        if (!string.IsNullOrWhiteSpace(configuration.Model))
            arguments.Add("--model");

        if (!string.IsNullOrWhiteSpace(configuration.Prompt))
            arguments.Add(configuration.Prompt);

        if (configuration.ExtraArguments is { Count: > 0 })
            arguments.AddRange(configuration.ExtraArguments);

        return arguments;
    }

    private static IReadOnlyCollection<string> DefaultEnvironmentAllowlist() => Array.Empty<string>();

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
        foreach (var candidate in ResolveExecutableCandidates(name))
        {
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    private static IEnumerable<string> ResolveExecutableCandidates(string name)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var extensions = new[] { ".exe", ".cmd", ".bat", ".com" };
            var pathVar = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (var directory in pathVar.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                foreach (var extension in extensions)
                    yield return Path.Combine(directory, name + extension);
            }
        }
        else
        {
            yield return name;
            yield return Path.Combine("/usr/local/bin", name);
            yield return Path.Combine("/usr/bin", name);
            yield return Path.Combine("/opt/homebrew/bin", name);
        }
    }
}