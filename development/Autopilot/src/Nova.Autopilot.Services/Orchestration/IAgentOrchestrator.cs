using Nova.Platform.Contracts;

namespace Nova.Autopilot.Services.Orchestration;

/// <summary>
/// Central orchestrator coordinating agent execution for a task lifecycle.
/// </summary>
public interface IAgentOrchestrator
{
    /// <summary>
    /// Executes the implementer agent for a task, then the reviewer agent,
    /// recording results. Max 2 repair cycles before escalation.
    /// </summary>
    Task<OrchestrationResult> ExecuteTaskAsync(
        string taskId,
        string prompt,
        string workingDirectory,
        CancellationToken cancellationToken = default);
}

public sealed record OrchestrationResult(
    string TaskId,
    bool Succeeded,
    int RepairCycles,
    string? ErrorMessage);
