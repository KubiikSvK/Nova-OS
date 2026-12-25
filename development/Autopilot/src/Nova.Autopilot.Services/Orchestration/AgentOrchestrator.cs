using Nova.Autopilot.Services.Agents;
using Nova.Platform.Contracts;
using Nova.Platform.Processes;

namespace Nova.Autopilot.Services.Orchestration;

/// <summary>
/// Default implementation of <see cref="IAgentOrchestrator"/>.
/// Sequentially runs Implementer then Reviewer; max 2 repair cycles.
/// </summary>
public sealed class AgentOrchestrator : IAgentOrchestrator
{
    private readonly IEnumerable<IAgentProvider> _providers;
    private readonly AgentRegistry _registry;

    public AgentOrchestrator(IEnumerable<IAgentProvider> providers, AgentRegistry registry)
    {
        _providers = providers ?? throw new ArgumentNullException(nameof(providers));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    public async Task<OrchestrationResult> ExecuteTaskAsync(
        string taskId,
        string prompt,
        string workingDirectory,
        CancellationToken cancellationToken = default)
    {
        var implementer = _providers.FirstOrDefault(p => p.Role == AgentRole.Implementer);
        var reviewer = _providers.FirstOrDefault(p => p.Role == AgentRole.Reviewer);

        if (implementer is null || reviewer is null)
            return new OrchestrationResult(taskId, false, 0, "Missing implementer or reviewer provider.");

        var policy = ProcessExecutionPolicy.Default(workingDirectory);
        int repairCycles = 0;

        while (repairCycles <= 2)
        {
            // Implementer run
            var implRunId = Guid.NewGuid().ToString("N");
            _registry.Register(implRunId, taskId, AgentRole.Implementer, implementer.Name);
            _registry.UpdateStatus(implRunId, AgentStatus.Running);

            var implResult = await implementer.ExecuteAsync(taskId, prompt, workingDirectory, policy, cancellationToken);
            _registry.UpdateStatus(implRunId, implResult.Succeeded ? AgentStatus.Completed : AgentStatus.Failed);

            if (!implResult.Succeeded)
                return new OrchestrationResult(taskId, false, repairCycles, implResult.ErrorMessage);

            // Reviewer run
            var revRunId = Guid.NewGuid().ToString("N");
            _registry.Register(revRunId, taskId, AgentRole.Reviewer, reviewer.Name);
            _registry.UpdateStatus(revRunId, AgentStatus.Running);

            var revResult = await reviewer.ExecuteAsync(taskId, prompt, workingDirectory, policy, cancellationToken);
            _registry.UpdateStatus(revRunId, revResult.Succeeded ? AgentStatus.Completed : AgentStatus.Failed);

            if (revResult.Succeeded)
                return new OrchestrationResult(taskId, true, repairCycles, null);

            // Repair cycle
            repairCycles++;
            if (repairCycles > 2)
                return new OrchestrationResult(taskId, false, repairCycles, "Max repair cycles exceeded; escalated.");
        }

        return new OrchestrationResult(taskId, false, repairCycles, "Unexpected exit.");
    }
}