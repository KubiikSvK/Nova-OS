namespace Nova.Autopilot.Storage;

/// <summary>
/// A task record persisted in storage. Represents a unit of work in the
/// NØVA Development Autopilot task lifecycle.
/// </summary>
/// <param name="TaskId">Stable task identifier (correlation-aware).</param>
/// <param name="CorrelationId">Distributed tracing correlation ID.</param>
/// <param name="Status">Current lifecycle status.</param>
/// <param name="Role">The agent role assigned to this task.</param>
/// <param name="Description">Human-readable task description.</param>
/// <param name="WorkspacePath">Absolute workspace path for the task.</param>
/// <param name="TargetBranch">Target branch for integration.</param>
/// <param name="CreatedUtc">Creation timestamp UTC.</param>
/// <param name="UpdatedUtc">Last update timestamp UTC.</param>
/// <param name="WorkflowId">Workflow identifier this task belongs to.</param>
public readonly record struct TaskRecord(
    string TaskId,
    string CorrelationId,
    TaskStatus Status,
    AgentRole Role,
    string Description,
    string WorkspacePath,
    string? TargetBranch,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc,
    string WorkflowId)
{
    public TaskRecord WithStatus(TaskStatus status)
        => this with { Status = status, UpdatedUtc = DateTimeOffset.UtcNow };
}

/// <summary>
/// An append-only event emitted for a task. Every state transition and
/// significant lifecycle action (approval decision, recovery, cancellation)
/// is recorded here once and never mutated or deleted.
/// </summary>
/// <param name="EventId">Stable event identifier.</param>
/// <param name="TaskId">Task the event belongs to.</param>
/// <param name="FromStatus">Status before the transition, if any.</param>
/// <param name="ToStatus">Status after the transition, if any.</param>
/// <param name="EventType">Category of the event (state transition, approval, recovery, cancellation, ...).</param>
/// <param name="Actor">Actor that caused the event (system, user, agent).</param>
/// <param name="CorrelationId">Correlation/tracing identifier, if any.</param>
/// <param name="CreatedUtc">Event timestamp UTC.</param>
/// <param name="Details">Structured event details, if any.</param>
public readonly record struct TaskEvent(
    string EventId,
    string TaskId,
    string? FromStatus,
    string? ToStatus,
    string EventType,
    string? Actor,
    string? CorrelationId,
    DateTimeOffset CreatedUtc,
    string? Details)
{
    public TaskEvent WithDetails(string details)
        => this with { Details = details };
}

/// <summary>
/// A persisted approval decision for a task awaiting human or policy approval.
/// </summary>
/// <param name="ApprovalId">Stable approval identifier.</param>
/// <param name="TaskId">Task that requires approval.</param>
/// <param name="RequestedBy">Actor that requested approval.</param>
/// <param name="RequestedUtc">Timestamp the approval was requested.</param>
/// <param name="Decision">Decision (Pending, Approved, Rejected).</param>
/// <param name="DecidedBy">Actor that decided, if decided.</param>
/// <param name="DecidedUtc">Timestamp of the decision, if any.</param>
/// <param name="Reason">Decision reason or rationale.</param>
/// <param name="PolicyDetails">Snapshot of the policy evaluation that produced the approval request, if any.</param>
public readonly record struct ApprovalRecord(
    string ApprovalId,
    string TaskId,
    string RequestedBy,
    DateTimeOffset RequestedUtc,
    string Decision,
    string? DecidedBy,
    DateTimeOffset? DecidedUtc,
    string? Reason,
    string? PolicyDetails)
{
    public bool IsPending => Decision == "Pending";
    public bool IsResolved => Decision is "Approved" or "Rejected";
}

/// <summary>
/// A workspace prepared for a task attempt: path, metadata and the attempt it
/// belongs to.
/// </summary>
/// <param name="WorkspaceId">Stable workspace identifier.</param>
/// <param name="TaskId">Task the workspace is used for.</param>
/// <param name="AttemptId">Attempt that created/uses the workspace, if any.</param>
/// <param name="Path">Absolute workspace path.</param>
/// <param name="CreatedUtc">Creation timestamp UTC.</param>
/// <param name="CreatedBy">Actor that created the workspace.</param>
public readonly record struct WorkspaceRecord(
    string WorkspaceId,
    string TaskId,
    string? AttemptId,
    string Path,
    DateTimeOffset CreatedUtc,
    string CreatedBy);

/// <summary>
/// A record of an interrupted task detected at startup, and the decision taken
/// about it. Recovery never silently resumes uncertain operations.
/// </summary>
/// <param name="RecoveryId">Stable recovery identifier.</param>
/// <param name="TaskId">Task that was interrupted.</param>
/// <param name="DetectedUtc">Timestamp the interruption was detected.</param>
/// <param name="Reason">Why the task was considered interrupted.</param>
/// <param name="Resolution">Resolution action (NeedsRecovery, Queued, Cancelled, escalated).</param>
/// <param name="Details">Structured recovery details, if any.</param>
public readonly record struct RecoveryRecord(
    string RecoveryId,
    string TaskId,
    DateTimeOffset DetectedUtc,
    string Reason,
    string Resolution,
    string? Details);

/// <summary>
/// Resolution values for <see cref="RecoveryRecord"/>. The <see cref="RecoveryRecord.Resolution"/>
/// field is a string, so these constants keep callers consistent without introducing a new enum type.
/// </summary>
public static class RecoveryResolution
{
    public const string Restored = "Restored";
    public const string Queued = "Queued";
    public const string Cancelled = "Cancelled";
    public const string Escalated = "Escalated";
}

/// <param name="AttemptId">Stable attempt identifier.</param>
/// <param name="TaskId">Parent task identifier.</param>
/// <param name="StartedUtc">Execution start timestamp UTC.</param>
/// <param name="CompletedUtc">Execution completion timestamp UTC.</param>
/// <param name="Outcome">Execution outcome.</param>
/// <param name="ExitCode">Process exit code, if applicable.</param>
/// <param name="ErrorCode">Storage/platform error code on failure.</param>
/// <param name="Message">Human-readable result message.</param>
public readonly record struct ExecutionHistoryRecord(
    string AttemptId,
    string TaskId,
    DateTimeOffset StartedUtc,
    DateTimeOffset? CompletedUtc,
    ExecutionOutcome Outcome,
    int? ExitCode,
    string? ErrorCode,
    string? Message)
{
    public ExecutionHistoryRecord WithOutcome(ExecutionOutcome outcome, int? exitCode = null, string? errorCode = null, string? message = null)
        => this with { Outcome = outcome, CompletedUtc = DateTimeOffset.UtcNow, ExitCode = exitCode, ErrorCode = errorCode, Message = message };
}

/// <summary>
/// An evidence bundle: a set of files captured for a task attempt, stored as
/// relative paths and content hashes for tamper evidence.
/// </summary>
/// <param name="BundleId">Stable bundle identifier.</param>
/// <param name="TaskId">Parent task identifier.</param>
/// <param name="AttemptId">Parent attempt identifier.</param>
/// <param name="CreatedUtc">Creation timestamp UTC.</param>
/// <param name="FileCount">Number of files in the bundle.</param>
/// <param name="TotalBytes">Total size of all files in bytes.</param>
public readonly record struct EvidenceBundle(
    string BundleId,
    string TaskId,
    string AttemptId,
    DateTimeOffset CreatedUtc,
    int FileCount,
    long TotalBytes);

/// <summary>
/// A skill registry record persisted in storage. Tracks skill metadata,
/// approval state, and version compatibility for the Autopilot skills engine.
/// </summary>
/// <param name="SkillId">Stable skill identifier.</param>
/// <param name="Name">The skill's unique name/identifier.</param>
/// <param name="Description">Human-readable description of the skill.</param>
/// <param name="Version">Version or commit hash identifying the skill version.</param>
/// <param name="Compatibility">Platform or framework compatibility constraints.</param>
/// <param name="Safety">Safety classification (e.g. trusted, sandboxed, untrusted).</param>
/// <param name="Maintainability">Maintainability hint (e.g. active, unmaintained, deprecated).</param>
/// <param name="Keywords">Comma-separated keywords for matching.</param>
/// <param name="Approved">True when the skill has been explicitly approved.</param>
/// <param name="CreatedUtc">Creation timestamp UTC.</param>
/// <param name="UpdatedUtc">Last update timestamp UTC.</param>
public readonly record struct SkillRegistryRecord(
    string SkillId,
    string Name,
    string Description,
    string Version,
    string Compatibility,
    string Safety,
    string Maintainability,
    string Keywords,
    bool Approved,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc)
{
    public SkillRegistryRecord WithApproval(bool approved)
        => this with { Approved = approved, UpdatedUtc = DateTimeOffset.UtcNow };
}

/// <summary>
/// A record of an agent run within the orchestration flow.
/// </summary>
/// <param name="AgentRunId">Stable agent run identifier.</param>
/// <param name="TaskId">Task the agent run belongs to.</param>
/// <param name="Role">Agent role (Implementer/Reviewer).</param>
/// <param name="Provider">Provider name (ClaudeCode/Codex).</param>
/// <param name="Status">Current agent status.</param>
/// <param name="StartedUtc">Start timestamp UTC.</param>
/// <param name="CompletedUtc">Completion timestamp UTC, if completed.</param>
/// <param name="ExitCode">Process exit code, if applicable.</param>
/// <param name="Output">Captured output, if any.</param>
/// <param name="ErrorMessage">Error message, if failed.</param>
public readonly record struct AgentRunRecord(
    string AgentRunId,
    string TaskId,
    AgentRole Role,
    string Provider,
    AgentStatus Status,
    DateTimeOffset StartedUtc,
    DateTimeOffset? CompletedUtc,
    int? ExitCode,
    string? Output,
    string? ErrorMessage)
{
    public AgentRunRecord WithStatus(AgentStatus status)
        => this with { Status = status, CompletedUtc = DateTimeOffset.UtcNow };
}

/// <summary>
/// A dependency between two tasks in a workflow.
/// </summary>
/// <param name="WorkflowId">Workflow identifier.</param>
/// <param name="TaskId">Task that depends on another.</param>
/// <param name="DependsOnTaskId">The task that must complete first.</param>
/// <param name="CreatedUtc">Timestamp when the dependency was recorded.</param>
public readonly record struct TaskDependencyRecord(
    string WorkflowId,
    string TaskId,
    string DependsOnTaskId,
    DateTimeOffset CreatedUtc);
