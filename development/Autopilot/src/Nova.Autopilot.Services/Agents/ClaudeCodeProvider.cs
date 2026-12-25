using Nova.Platform.Contracts;
using Nova.Platform.Processes;

namespace Nova.Autopilot.Services.Agents;

/// <summary>
/// Adapter for the Claude Code CLI as an Implementer agent.
/// </summary>
public sealed class ClaudeCodeProvider : IAgentProvider
{
    private readonly ISafeProcessRunner _runner;

    public ClaudeCodeProvider(ISafeProcessRunner runner)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
    }

    public string Name => "ClaudeCode";
    public AgentRole Role => AgentRole.Implementer;

    public Task<ProcessResult> ExecuteAsync(
        string taskId,
        string prompt,
        string workingDirectory,
        ProcessExecutionPolicy policy,
        CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "-p", prompt, "--output-format", "text" };
        return _runner.RunAsync("claude", args, policy, cancellationToken);
    }
}