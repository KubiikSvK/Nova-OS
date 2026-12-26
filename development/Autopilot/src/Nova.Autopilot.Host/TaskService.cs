namespace Nova.Autopilot.Host;

using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;

/// <summary>
/// Service layer for task lifecycle operations. Wraps <see cref="IStorage"/> with
/// validation, correlation tracking, and structured logging.
/// </summary>
public sealed class TaskService
{
    private readonly IStorage _storage;
    private readonly ILogger _logger;

    /// <summary>Creates a task service.</summary>
    public TaskService(IStorage storage, ILogger logger)
    {
        _storage = storage;
        _logger = logger;
    }

    /// <summary>Creates a new task in <see cref="TaskStatus.Draft"/> status.</summary>
    public async Task<Result<TaskRecord>> CreateTaskAsync(
        CorrelationId correlationId,
        string description,
        AgentRole role,
        string workspacePath,
        string? targetBranch,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return Result<TaskRecord>.Failure(ErrorCodes.InvalidArgument, "Description is required.");
        }

        if (string.IsNullOrWhiteSpace(workspacePath))
        {
            return Result<TaskRecord>.Failure(ErrorCodes.InvalidArgument, "Workspace path is required.");
        }

        var taskId = Guid.NewGuid().ToString("N");
        var now = DateTimeOffset.UtcNow;
        var record = new TaskRecord(
            taskId,
            correlationId.Value,
            TaskStatus.Draft,
            role,
            description,
            workspacePath,
            targetBranch,
            now,
            now,
            correlationId.Value);

        var result = await _storage.CreateTaskAsync(record, cancellationToken);
        if (result.IsFailure)
        {
            _logger.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                "Nova.Autopilot.Host",
                "TaskService",
                Severity.Error,
                "CreateTaskFailed",
                $"Failed to create task: {result.Message}",
                correlationId.Value,
                properties: new Dictionary<string, string>
                {
                    ["taskId"] = taskId,
                    ["errorCode"] = result.ErrorCode,
                }));

            return Result<TaskRecord>.Failure(result.ErrorCode, result.Message);
        }

        _logger.Log(new LogEvent(
            DateTimeOffset.UtcNow,
            "Nova.Autopilot.Host",
            "TaskService",
            Severity.Information,
            "TaskCreated",
            $"Task created: {taskId}",
            correlationId.Value,
            properties: new Dictionary<string, string>
            {
                ["taskId"] = taskId,
                ["status"] = TaskStatus.Draft.ToString(),
                ["role"] = role.ToString(),
                ["workspacePath"] = workspacePath,
            }));

        return Result<TaskRecord>.Success(record);
    }

    /// <summary>Retrieves a task by its ID.</summary>
    public async Task<Result<TaskRecord>> GetTaskAsync(string taskId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(taskId))
        {
            return Result<TaskRecord>.Failure(ErrorCodes.InvalidArgument, "Task ID is required.");
        }

        return await _storage.GetTaskAsync(taskId, cancellationToken);
    }

    /// <summary>Lists tasks, optionally filtered by status.</summary>
    public async Task<Result<IReadOnlyList<TaskRecord>>> ListTasksAsync(
        TaskStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        return await _storage.ListTasksAsync(status, cancellationToken);
    }

    /// <summary>Updates a task's status with state-machine validation.</summary>
    public async Task<Result> UpdateTaskStatusAsync(
        string taskId,
        TaskStatus status,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(taskId))
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "Task ID is required.");
        }

        var getResult = await _storage.GetTaskAsync(taskId, cancellationToken);
        if (getResult.IsFailure)
        {
            return Result.Failure(getResult.ErrorCode, getResult.Message);
        }

        var previousStatus = getResult.Value.Status;

        if (!IsValidTransition(previousStatus, status))
        {
            _logger.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                "Nova.Autopilot.Host",
                "TaskService",
                Severity.Warning,
                "TaskStatusTransitionRejected",
                $"Task {taskId} status transition rejected: {previousStatus} -> {status}",
                getResult.Value.CorrelationId,
                properties: new Dictionary<string, string>
                {
                    ["taskId"] = taskId,
                    ["previousStatus"] = previousStatus.ToString(),
                    ["requestedStatus"] = status.ToString(),
                    ["reason"] = "InvalidStateTransition",
                }));

            return Result.Failure(ErrorCodes.InvalidState,
                $"Cannot transition task from {previousStatus} to {status}.");
        }

        var result = await _storage.UpdateTaskStatusAsync(taskId, status, cancellationToken);

        if (result.IsSuccess)
        {
            _logger.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                "Nova.Autopilot.Host",
                "TaskService",
                Severity.Information,
                "TaskStatusChanged",
                $"Task {taskId} status changed: {previousStatus} -> {status}",
                getResult.Value.CorrelationId,
                properties: new Dictionary<string, string>
                {
                    ["taskId"] = taskId,
                    ["previousStatus"] = previousStatus.ToString(),
                    ["newStatus"] = status.ToString(),
                }));
        }

        return result;
    }

    /// <summary>
    /// Returns <c>true</c> when <paramref name="to"/> is a valid lifecycle
    /// transition from <paramref name="from"/> per PROMPT.md §4.
    /// </summary>
    private static bool IsValidTransition(TaskStatus from, TaskStatus to)
    {
        if (from == to)
        {
            return false;
        }

        return _validTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to);
    }

    private static readonly IReadOnlyDictionary<TaskStatus, HashSet<TaskStatus>> _validTransitions =
        new Dictionary<TaskStatus, HashSet<TaskStatus>>
        {
            [TaskStatus.Draft] = new() { TaskStatus.Analyzing, TaskStatus.Cancelled },
            [TaskStatus.Analyzing] = new() { TaskStatus.Proposed },
            [TaskStatus.Proposed] = new() { TaskStatus.AwaitingApproval },
            [TaskStatus.AwaitingApproval] = new() { TaskStatus.Queued, TaskStatus.Cancelled, TaskStatus.Failed },
            [TaskStatus.Queued] = new() { TaskStatus.PreparingWorkspace },
            [TaskStatus.PreparingWorkspace] = new() { TaskStatus.Running },
            [TaskStatus.Running] = new() { TaskStatus.Validating, TaskStatus.Failed },
            [TaskStatus.Validating] = new() { TaskStatus.Reviewing, TaskStatus.Repairing, TaskStatus.Failed },
            [TaskStatus.Reviewing] = new() { TaskStatus.Completed, TaskStatus.Repairing, TaskStatus.Escalated },
            [TaskStatus.Repairing] = new() { TaskStatus.Running, TaskStatus.Validating },
            [TaskStatus.Completed] = new(),
            [TaskStatus.Failed] = new() { TaskStatus.NeedsRecovery, TaskStatus.Cancelled },
            [TaskStatus.NeedsRecovery] = new() { TaskStatus.Queued, TaskStatus.Analyzing },
            [TaskStatus.Escalated] = new() { TaskStatus.Cancelled },
            [TaskStatus.Cancelled] = new(),
        };

    /// <summary>Cancels a task by transitioning it to <see cref="TaskStatus.Cancelled"/>.</summary>
    public async Task<Result> CancelTaskAsync(string taskId, CancellationToken cancellationToken = default)
    {
        return await UpdateTaskStatusAsync(taskId, TaskStatus.Cancelled, cancellationToken);
    }
}
