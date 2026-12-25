using System.Collections.Concurrent;
using Nova.Platform.Contracts;

namespace Nova.Autopilot.Services.Agents;

/// <summary>
/// In-memory registry tracking agent runs and their status.
/// </summary>
public sealed class AgentRegistry
{
    private readonly ConcurrentDictionary<string, AgentRunState> _runs = new();

    public void Register(string runId, string taskId, AgentRole role, string provider)
    {
        _runs[runId] = new AgentRunState(runId, taskId, role, provider, AgentStatus.Idle, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
    }

    public void UpdateStatus(string runId, AgentStatus status)
    {
        if (_runs.TryGetValue(runId, out var existing))
        {
            _runs[runId] = existing with { Status = status, UpdatedUtc = DateTimeOffset.UtcNow };
        }
    }

    public AgentRunState? Get(string runId) =>
        _runs.TryGetValue(runId, out var s) ? s : null;

    public IReadOnlyCollection<AgentRunState> GetAll() => _runs.Values.ToArray();

    public IReadOnlyCollection<AgentRunState> GetByTask(string taskId) =>
        _runs.Values.Where(r => r.TaskId == taskId).ToArray();

    public sealed record AgentRunState(
        string RunId,
        string TaskId,
        AgentRole Role,
        string Provider,
        AgentStatus Status,
        DateTimeOffset StartedUtc,
        DateTimeOffset UpdatedUtc);
}