using Nova.Platform.Contracts;
using Nova.Platform.Processes;

namespace Nova.Autopilot.Services.Agents;

/// <summary>
/// Provides a managed agent process execution for a specific agent role.
/// </summary>
public interface IAgentProvider
{
    /// <summary>The provider name (e.g. "ClaudeCode", "Codex").</summary>
    string Name { get; }

    /// <summary>The agent role this provider serves.</summary>
    AgentRole Role { get; }

    /// <summary>
    /// Executes an agent run for the given task, returning the process result.
    /// </summary>
    Task<ProcessResult> ExecuteAsync(
        string taskId,
        string prompt,
        string workingDirectory,
        ProcessExecutionPolicy policy,
        CancellationToken cancellationToken = default);
}