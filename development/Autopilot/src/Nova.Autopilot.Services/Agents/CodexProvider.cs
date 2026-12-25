using Nova.Platform.Contracts;
using Nova.Platform.Processes;

namespace Nova.Autopilot.Services.Agents;

/// <summary>
/// Adapter for the Codex CLI as a Reviewer agent.
/// </summary>
public sealed class CodexProvider : IAgentProvider
{
    private readonly ISafeProcessRunner _runner;

    public CodexProvider(ISafeProcessRunner runner)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
    }

    public string Name => "Codex";
    public AgentRole Role => AgentRole.Reviewer;

    public Task<ProcessResult> ExecuteAsync(
        string taskId,
        string prompt,
        string workingDirectory,
        ProcessExecutionPolicy policy,
        CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "exec", prompt };
        return _runner.RunAsync("codex", args, policy, cancellationToken);
    }
}