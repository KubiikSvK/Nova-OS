namespace Nova.Platform.Contracts;

/// <summary>
/// Severity levels for events, log entries, review findings, and policy decisions.
/// </summary>
public enum Severity
{
    Debug,
    Information,
    Warning,
    Error,
    Critical,
}

/// <summary>
/// The current status of a task within its lifecycle.
/// Defined per PROMPT.md §4: Draft, Analyzing, Proposed, AwaitingApproval,
/// Queued, PreparingWorkspace, Running, Validating, Reviewing, Repairing,
/// Completed, Failed, Escalated, Cancelled, NeedsRecovery.
/// </summary>
public enum TaskStatus
{
    Draft,
    Analyzing,
    Proposed,
    AwaitingApproval,
    Queued,
    PreparingWorkspace,
    Running,
    Implementing,
    Validating,
    Reviewing,
    Repairing,
    Completed,
    Failed,
    Escalated,
    Cancelled,
    Ready,
    NeedsRecovery,
}

/// <summary>
/// The outcome category of an agent run, build, test, or review execution.
/// </summary>
public enum ExecutionOutcome
{
    NotRun,
    Skipped,
    Blocked,
    Passed,
    Failed,
}

/// <summary>
/// The role an agent plays in the orchestration flow.
/// </summary>
public enum AgentRole
{
    Unknown,
    Implementer,
    Reviewer,
}

/// <summary>
/// Classification of a policy decision or escalation.
/// </summary>
public enum PolicyDecision
{
    Allowed,
    Denied,
    RequiresAuthorization,
    Escalated,
}

/// <summary>
/// Runtime status of an agent process within the orchestration flow.
/// </summary>
public enum AgentStatus
{
    Idle,
    Starting,
    Running,
    Completed,
    Failed,
    Cancelled,
    TimedOut,
}
