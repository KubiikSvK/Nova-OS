using Nova.Autopilot.Services.Agents;
using Nova.Autopilot.Services.Orchestration;
using Nova.Autopilot.Services.Planning;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Scheduling
{
    /// <summary>
    /// Implements task scheduling with dependency management, parallel execution,
    /// lifecycle state transitions, orchestration integration, retry/recovery, and
    /// persistent state restoration after restart.
    /// </summary>
    public sealed class TaskScheduler : ITaskScheduler
    {
        private readonly ITaskPlanner _planner;
        private readonly IAgentOrchestrator _orchestrator;
        private readonly AgentRegistry _agentRegistry;
        private readonly IStorage _storage;
        private readonly ILogger _logger;

        // Per-task execution state
        private readonly ConcurrentDictionary<string, TaskScheduleStatus> _taskStatuses = new();
        private readonly ConcurrentDictionary<string, TaskExecutionState> _taskExecutionStates = new();
        private readonly ConcurrentDictionary<string, DependencyGraph> _dependencyGraphs = new();
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _cancellationTokens = new();

        // Retry and recovery
        private const int MaxRetryCount = 2;
        private static readonly Random _random = new Random();

        /// <summary>
        /// Creates a new task scheduler.
        /// </summary>
        /// <param name="planner">Task planner for creating plans.</param>
        /// <param name="orchestrator">Agent orchestrator for executing tasks.</param>
        /// <param name="agentRegistry">Registry for tracking agent runs.</param>
        /// <param name="storage">Persistent storage for task state.</param>
        /// <param name="logger">Logger for diagnostic output.</param>
        public TaskScheduler(
            ITaskPlanner planner,
            IAgentOrchestrator orchestrator,
            AgentRegistry agentRegistry,
            IStorage storage,
            ILogger logger)
        {
            _planner = planner;
            _orchestrator = orchestrator;
            _agentRegistry = agentRegistry;
            _storage = storage;
            _logger = logger;
        }

        /// <inheritdoc/>
        public async Task<ScheduleResult> ScheduleAsync(WorkflowPlan workflowPlan, CancellationToken cancellationToken = default)
        {
            if (workflowPlan.Tasks.Count == 0)
            {
                return new ScheduleResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Workflow plan must contain at least one task."
                };
            }

            var validationResult = await _planner.ValidatePlanAsync(workflowPlan, cancellationToken);
            if (!validationResult.IsValid)
            {
                return new ScheduleResult
                {
                    IsSuccess = false,
                    ErrorMessage = string.Join("; ", validationResult.Errors)
                };
            }

            var scheduledTaskIds = new List<string>();

            try
            {
                // Register all tasks as Draft in persistent storage
                foreach (var taskDef in workflowPlan.Tasks)
                {
                    var taskId = taskDef.TaskId;
                    var now = DateTimeOffset.UtcNow;

                    var taskRecord = new TaskRecord(
                        taskId,
                        workflowPlan.WorkflowId,
                        Nova.Platform.Contracts.TaskStatus.Draft,
                        taskDef.Role,
                        taskDef.Description,
                        "",
                        null,
                        now,
                        now,
                        workflowPlan.WorkflowId);

                    var createResult = await _storage.CreateTaskAsync(taskRecord, cancellationToken);

                    if (createResult.IsFailure)
                    {
                        return new ScheduleResult
                        {
                            IsSuccess = false,
                            ErrorMessage = $"Failed to create task {taskId}: {createResult.Message}",
                            ScheduledTaskIds = scheduledTaskIds
                        };
                    }

                    _taskStatuses[taskId] = new TaskScheduleStatus
                    {
                        TaskId = taskId,
                        Status = Nova.Platform.Contracts.TaskStatus.Draft,
                        DependenciesSatisfied = true,
                        Outcome = ExecutionOutcome.NotRun
                    };

                    _taskExecutionStates[taskId] = new TaskExecutionState
                    {
                        TaskId = taskId,
                        Status = Nova.Platform.Contracts.TaskStatus.Draft,
                        RetryCount = 0,
                        CreatedUtc = now
                    };

                    scheduledTaskIds.Add(taskId);
                }

                // Build dependency graph for this workflow
                var dependencies = new Dictionary<string, List<string>>();
                foreach (var taskDef in workflowPlan.Tasks)
                {
                    var taskId = taskDef.TaskId;
                    if (workflowPlan.Dependencies.TryGetValue(taskId, out var deps))
                    {
                        dependencies[taskId] = new List<string>(deps);
                    }
                    else
                    {
                        dependencies[taskId] = new List<string>();
                    }
                }

                // Persist dependencies to storage
                foreach (var taskDef in workflowPlan.Tasks)
                {
                    var taskId = taskDef.TaskId;
                    if (workflowPlan.Dependencies.TryGetValue(taskId, out var deps))
                    {
                        foreach (var dep in deps)
                        {
                            var depResult = await _storage.AddDependencyAsync(workflowPlan.WorkflowId, taskId, dep, cancellationToken);
                            if (depResult.IsFailure)
                            {
                                return new ScheduleResult
                                {
                                    IsSuccess = false,
                                    ErrorMessage = $"Failed to add dependency {dep} -> {taskId}: {depResult.Message}",
                                    ScheduledTaskIds = scheduledTaskIds
                                };
                            }
                        }
                    }
                }

                var graph = new DependencyGraph
                {
                    WorkflowId = workflowPlan.WorkflowId,
                    TaskIds = scheduledTaskIds,
                    Dependencies = dependencies,
                    CompletedTaskIds = new HashSet<string>(),
                    FailedTaskIds = new HashSet<string>()
                };
                _dependencyGraphs[workflowPlan.WorkflowId] = graph;

                _logger.Log(new LogEvent(
                    DateTimeOffset.UtcNow,
                    "Nova.Autopilot.Services.Scheduling",
                    "TaskScheduler",
                    Severity.Information,
                    "WorkflowScheduled",
                    $"Workflow {workflowPlan.WorkflowId} scheduled with {scheduledTaskIds.Count} tasks",
                    workflowPlan.WorkflowId,
                    properties: new Dictionary<string, string>
                    {
                        ["workflowId"] = workflowPlan.WorkflowId,
                        ["taskCount"] = scheduledTaskIds.Count.ToString()
                    }));

                // Start execution in the background
                _ = ExecuteWorkflowAsync(workflowPlan.WorkflowId, cancellationToken);

                return new ScheduleResult
                {
                    IsSuccess = true,
                    ScheduledTaskIds = scheduledTaskIds
                };
            }
            catch (Exception ex)
            {
                _logger.Log(new LogEvent(
                    DateTimeOffset.UtcNow,
                    "Nova.Autopilot.Services.Scheduling",
                    "TaskScheduler",
                    Severity.Error,
                    "ScheduleFailed",
                    $"Failed to schedule workflow {workflowPlan.WorkflowId}: {ex.Message}",
                    workflowPlan.WorkflowId));

                return new ScheduleResult
                {
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    ScheduledTaskIds = scheduledTaskIds
                };
            }
        }

        /// <inheritdoc/>
        public Task<TaskScheduleStatus> GetTaskStatusAsync(string taskId, CancellationToken cancellationToken = default)
        {
            if (_taskStatuses.TryGetValue(taskId, out var status))
            {
                return Task.FromResult(status);
            }

            return Task.FromResult(new TaskScheduleStatus
            {
                TaskId = taskId,
                Status = Nova.Platform.Contracts.TaskStatus.Cancelled,
                DependenciesSatisfied = false,
                Outcome = ExecutionOutcome.Blocked
            });
        }

        /// <inheritdoc/>
        public Task<IReadOnlyList<TaskScheduleStatus>> GetAllTaskStatusesAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult((IReadOnlyList<TaskScheduleStatus>)_taskStatuses.Values.ToList());
        }

        /// <inheritdoc/>
        public async Task<Result> CancelTaskAsync(string taskId, CancellationToken cancellationToken = default)
        {
            if (!_taskStatuses.ContainsKey(taskId))
            {
                return Result.Failure(ErrorCodes.NotFound, $"Task {taskId} not found.");
            }

            var cancelResult = await _storage.UpdateTaskStatusAsync(taskId, Nova.Platform.Contracts.TaskStatus.Cancelled, cancellationToken);
            if (cancelResult.IsSuccess && _taskStatuses.TryGetValue(taskId, out var status))
            {
                _taskStatuses[taskId] = status with { Status = Nova.Platform.Contracts.TaskStatus.Cancelled };

                if (_cancellationTokens.TryGetValue(taskId, out var cts))
                {
                    cts.Cancel();
                }
            }

            return cancelResult;
        }

        // ========================================================================
        // Execution engine - dependency-driven scheduling with parallelism
        // ========================================================================

        private async Task ExecuteWorkflowAsync(string workflowId, CancellationToken parentCancellationToken)
        {
            if (!_dependencyGraphs.TryGetValue(workflowId, out var graph))
            {
                _logger.Log(new LogEvent(
                    DateTimeOffset.UtcNow,
                    "Nova.Autopilot.Services.Scheduling",
                    "TaskScheduler",
                    Severity.Error,
                    "WorkflowNotFound",
                    $"Workflow {workflowId} not found for execution.",
                    workflowId));
                return;
            }

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(parentCancellationToken);

            try
            {
                var remainingTasks = new HashSet<string>(graph.TaskIds.Where(t => !graph.CompletedTaskIds.Contains(t)));
                var runningTasks = new Dictionary<string, Task<TaskExecutionResult>>();

                while (remainingTasks.Count > 0 || runningTasks.Count > 0)
                {
                    linkedCts.Token.ThrowIfCancellationRequested();

                    // Start every task whose dependencies are all complete
                    var readyTasks = remainingTasks.Where(t =>
                        graph.Dependencies.TryGetValue(t, out var deps) &&
                        deps.All(d => graph.CompletedTaskIds.Contains(d))).ToList();

                    foreach (var taskId in readyTasks)
                    {
                        remainingTasks.Remove(taskId);
                        var cts = CancellationTokenSource.CreateLinkedTokenSource(linkedCts.Token);
                        _cancellationTokens[taskId] = cts;
                        runningTasks[taskId] = ExecuteTaskAsyncInternal(taskId, cts.Token);
                    }

                    if (runningTasks.Count == 0)
                    {
                        // No tasks ready and none running - remaining tasks are blocked
                        // (failed dependencies or circular dependency not caught earlier)
                        foreach (var stuckTaskId in remainingTasks)
                        {
                            await FailTaskAsync(stuckTaskId, "Dependencies cannot be satisfied.", linkedCts.Token);
                            graph.FailedTaskIds.Add(stuckTaskId);
                        }
                        remainingTasks.Clear();
                        break;
                    }

                    // Wait for at least one running task to complete
                    var completed = await Task.WhenAny(runningTasks.Values);
                    var completedId = runningTasks.First(kvp => kvp.Value == completed).Key;
                    runningTasks.Remove(completedId);

                    TaskExecutionResult result;
                    try
                    {
                        result = await completed;
                    }
                    catch (OperationCanceledException)
                    {
                        await CancelTaskInternalAsync(completedId, linkedCts.Token);
                        graph.FailedTaskIds.Add(completedId);
                        await BlockDependentsAsync(completedId, graph, remainingTasks, linkedCts.Token);
                        continue;
                    }
                    catch (Exception ex)
                    {
                        _logger.Log(new LogEvent(
                            DateTimeOffset.UtcNow,
                            "Nova.Autopilot.Services.Scheduling",
                            "TaskScheduler",
                            Severity.Error,
                            "TaskFaulted",
                            $"Task {completedId} faulted: {ex.Message}",
                            workflowId));
                        result = new TaskExecutionResult
                        {
                            TaskId = completedId,
                            Succeeded = false,
                            ErrorMessage = ex.Message
                        };
                    }

                    if (result.Succeeded)
                    {
                        await CompleteTaskAsync(completedId, linkedCts.Token);
                        graph.CompletedTaskIds.Add(completedId);
                    }
                    else
                    {
                        var resolvedAfterRetry = await RetryOrFailTaskAsync(completedId, result.ErrorMessage ?? "Task execution failed.", linkedCts.Token);
                        if (resolvedAfterRetry)
                        {
                            await CompleteTaskAsync(completedId, linkedCts.Token);
                            graph.CompletedTaskIds.Add(completedId);
                        }
                        else
                        {
                            graph.FailedTaskIds.Add(completedId);
                            await BlockDependentsAsync(completedId, graph, remainingTasks, linkedCts.Token);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Workflow was cancelled - running tasks will observe cancellation via their tokens
            }
            catch (Exception ex)
            {
                _logger.Log(new LogEvent(
                    DateTimeOffset.UtcNow,
                    "Nova.Autopilot.Services.Scheduling",
                    "TaskScheduler",
                    Severity.Error,
                    "WorkflowExecutionFaulted",
                    $"Workflow {workflowId} execution faulted: {ex.Message}",
                    workflowId));
            }
        }

        private async Task<TaskExecutionResult> ExecuteTaskAsyncInternal(string taskId, CancellationToken cancellationToken)
        {
            if (!_taskExecutionStates.TryGetValue(taskId, out var state))
            {
                return new TaskExecutionResult
                {
                    TaskId = taskId,
                    Succeeded = false,
                    ErrorMessage = $"Task {taskId} not found in execution state."
                };
            }

            // Lifecycle: Draft -> Queued -> Running
            await TransitionTaskAsync(taskId, Nova.Platform.Contracts.TaskStatus.Queued, cancellationToken);
            await TransitionTaskAsync(taskId, Nova.Platform.Contracts.TaskStatus.Running, cancellationToken);

            // Load task details from storage
            var taskRecordResult = await _storage.GetTaskAsync(taskId, cancellationToken);
            if (taskRecordResult.IsFailure)
            {
                return new TaskExecutionResult
                {
                    TaskId = taskId,
                    Succeeded = false,
                    ErrorMessage = $"Failed to load task {taskId}: {taskRecordResult.Message}"
                };
            }

            var taskRecord = taskRecordResult.Value;

            // Register agent run
            var runId = $"run-{taskId}-{Guid.NewGuid():N}";
            _agentRegistry.Register(runId, taskId, taskRecord.Role, "orchestrator");

            try
            {
                // Execute via orchestrator (Implementer then Reviewer internally)
                var orchestrationResult = await _orchestrator.ExecuteTaskAsync(
                    taskId,
                    taskRecord.Description,
                    taskRecord.WorkspacePath ?? "",
                    cancellationToken);

                _agentRegistry.UpdateStatus(runId, orchestrationResult.Succeeded ? AgentStatus.Completed : AgentStatus.Failed);

                if (orchestrationResult.Succeeded)
                {
                    return new TaskExecutionResult
                    {
                        TaskId = taskId,
                        Succeeded = true,
                        RepairCycles = orchestrationResult.RepairCycles
                    };
                }

                return new TaskExecutionResult
                {
                    TaskId = taskId,
                    Succeeded = false,
                    ErrorMessage = orchestrationResult.ErrorMessage ?? "Task execution failed.",
                    RepairCycles = orchestrationResult.RepairCycles
                };
            }
            catch (OperationCanceledException)
            {
                _agentRegistry.UpdateStatus(runId, AgentStatus.Cancelled);
                throw;
            }
            catch (Exception ex)
            {
                _agentRegistry.UpdateStatus(runId, AgentStatus.Failed);
                return new TaskExecutionResult
                {
                    TaskId = taskId,
                    Succeeded = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        private async Task TransitionTaskAsync(string taskId, Nova.Platform.Contracts.TaskStatus newStatus, CancellationToken cancellationToken)
        {
            // Persist status transition
            var storageResult = await _storage.UpdateTaskStatusAsync(taskId, newStatus, cancellationToken);
            if (storageResult.IsFailure)
            {
                _logger.Log(new LogEvent(
                    DateTimeOffset.UtcNow,
                    "Nova.Autopilot.Services.Scheduling",
                    "TaskScheduler",
                    Severity.Warning,
                    "TransitionFailed",
                    $"Failed to persist status transition for task {taskId} to {newStatus}: {storageResult.Message}",
                    taskId));
            }

            // Update in-memory status
            if (_taskStatuses.TryGetValue(taskId, out var status))
            {
                var now = DateTimeOffset.UtcNow;
                var updated = status with
                {
                    Status = newStatus,
                    StartedUtc = newStatus == Nova.Platform.Contracts.TaskStatus.Running && status.StartedUtc == null ? now : status.StartedUtc,
                    CompletedUtc = IsTerminalStatus(newStatus) ? now : status.CompletedUtc,
                    Outcome = MapStatusToOutcome(newStatus)
                };
                _taskStatuses[taskId] = updated;
            }

            // Update execution state
            if (_taskExecutionStates.TryGetValue(taskId, out var execState))
            {
                var now = DateTimeOffset.UtcNow;
                var updatedExec = execState with
                {
                    Status = newStatus,
                    StartedUtc = newStatus == Nova.Platform.Contracts.TaskStatus.Running && execState.StartedUtc == null ? now : execState.StartedUtc,
                    CompletedUtc = IsTerminalStatus(newStatus) ? now : execState.CompletedUtc
                };
                _taskExecutionStates[taskId] = updatedExec;
            }
        }

        private async Task CompleteTaskAsync(string taskId, CancellationToken cancellationToken)
        {
            await TransitionTaskAsync(taskId, Nova.Platform.Contracts.TaskStatus.Completed, cancellationToken);
        }

        private async Task<bool> RetryOrFailTaskAsync(string taskId, string errorMessage, CancellationToken cancellationToken)
        {
            if (!_taskExecutionStates.TryGetValue(taskId, out var state))
            {
                return false;
            }

            if (state.RetryCount < MaxRetryCount)
            {
                var updatedState = state with { RetryCount = state.RetryCount + 1 };
                _taskExecutionStates[taskId] = updatedState;

                _logger.Log(new LogEvent(
                    DateTimeOffset.UtcNow,
                    "Nova.Autopilot.Services.Scheduling",
                    "TaskScheduler",
                    Severity.Warning,
                    "TaskRetry",
                    $"Task {taskId} failed, retry {updatedState.RetryCount}/{MaxRetryCount}: {errorMessage}",
                    taskId));

                // Exponential backoff with jitter
                var delayMs = Math.Min(1000 * (1 << (updatedState.RetryCount - 1)) + _random.Next(0, 500), 10000);
                await Task.Delay(delayMs, cancellationToken);

                // Re-execute
                var result = await ExecuteTaskAsyncInternal(taskId, cancellationToken);
                if (result.Succeeded)
                {
                    return true;
                }

                return await RetryOrFailTaskAsync(taskId, result.ErrorMessage ?? "Task execution failed.", cancellationToken);
            }

            await FailTaskAsync(taskId, errorMessage, cancellationToken);
            return false;
        }

        private async Task FailTaskAsync(string taskId, string errorMessage, CancellationToken cancellationToken)
        {
            await TransitionTaskAsync(taskId, Nova.Platform.Contracts.TaskStatus.Failed, cancellationToken);
        }

        private async Task CancelTaskInternalAsync(string taskId, CancellationToken cancellationToken)
        {
            await TransitionTaskAsync(taskId, Nova.Platform.Contracts.TaskStatus.Cancelled, cancellationToken);
        }

        private async Task BlockDependentsAsync(string failedTaskId, DependencyGraph graph, HashSet<string> remainingTasks, CancellationToken cancellationToken)
        {
            var dependents = graph.TaskIds.Where(t =>
                graph.Dependencies.TryGetValue(t, out var deps) &&
                deps.Contains(failedTaskId) &&
                remainingTasks.Contains(t)).ToList();

            foreach (var dependent in dependents)
            {
                remainingTasks.Remove(dependent);
                await FailTaskAsync(dependent, $"Dependency {failedTaskId} failed.", cancellationToken);
                graph.FailedTaskIds.Add(dependent);
            }
        }

        private static bool IsTerminalStatus(Nova.Platform.Contracts.TaskStatus status)
        {
            return status == Nova.Platform.Contracts.TaskStatus.Completed
                || status == Nova.Platform.Contracts.TaskStatus.Failed
                || status == Nova.Platform.Contracts.TaskStatus.Cancelled
                || status == Nova.Platform.Contracts.TaskStatus.Escalated;
        }

        private static ExecutionOutcome MapStatusToOutcome(Nova.Platform.Contracts.TaskStatus status)
        {
            return status switch
            {
                Nova.Platform.Contracts.TaskStatus.Completed => ExecutionOutcome.Passed,
                Nova.Platform.Contracts.TaskStatus.Failed => ExecutionOutcome.Failed,
                Nova.Platform.Contracts.TaskStatus.Cancelled => ExecutionOutcome.Skipped,
                Nova.Platform.Contracts.TaskStatus.Escalated => ExecutionOutcome.Blocked,
                _ => ExecutionOutcome.NotRun
            };
        }

        // ========================================================================
        // Recovery - restore execution state from persistent storage after restart
        // ========================================================================

        /// <summary>
        /// Recovers execution state from persistent storage for all non-terminal tasks,
        /// including rebuilding the dependency graph.
        /// Call this after a restart to resume in-flight workflows.
        /// </summary>
        public async Task RecoverFromStorageAsync(CancellationToken cancellationToken = default)
        {
            var tasksResult = await _storage.ListTasksAsync(null, cancellationToken);
            if (!tasksResult.IsSuccess)
            {
                _logger.Log(new LogEvent(
                    DateTimeOffset.UtcNow,
                    "Nova.Autopilot.Services.Scheduling",
                    "TaskScheduler",
                    Severity.Error,
                    "RecoveryFailed",
                    $"Failed to load tasks: {tasksResult.Message}",
                    string.Empty));
                return;
            }
            var tasks = tasksResult.Value!;
            var allTaskIds = tasks.Select(t => t.TaskId).ToList();

            var workflowTasks = new Dictionary<string, List<TaskRecord>>();
            var workflowDeps = new Dictionary<string, Dictionary<string, List<string>>>();

            foreach (var task in tasks)
            {
                if (!workflowTasks.TryGetValue(task.WorkflowId, out var taskList))
                {
                    taskList = new List<TaskRecord>();
                    workflowTasks[task.WorkflowId] = taskList;
                    workflowDeps[task.WorkflowId] = new Dictionary<string, List<string>>();
                }
                taskList.Add(task);
            }

            // Group dependencies by workflow
            var taskWorkflowMap = tasks.ToDictionary(t => t.TaskId, t => t.WorkflowId);
            foreach (var workflowId in workflowTasks.Keys)
            {
                var workflowTaskIds = workflowTasks[workflowId].Select(t => t.TaskId).ToList();
                var depResult = await _storage.ListDependenciesAsync(workflowTaskIds, workflowId, cancellationToken);
                if (!depResult.IsSuccess)
                {
                    _logger.Log(new LogEvent(
                        DateTimeOffset.UtcNow,
                        "Nova.Autopilot.Services.Scheduling",
                        "TaskScheduler",
                        Severity.Error,
                        "RecoveryFailed",
                        $"Failed to load dependencies for workflow {workflowId}: {depResult.Message}",
                        string.Empty));
                    return;
                }
                var depsDict = depResult.Value!.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ToList());
                workflowDeps[workflowId] = depsDict;
            }

            foreach (var workflowId in workflowTasks.Keys)
            {
                var tasksInWorkflow = workflowTasks[workflowId];
                var depsInWorkflow = workflowDeps[workflowId];

                var graph = new DependencyGraph
                {
                    WorkflowId = workflowId,
                    TaskIds = tasksInWorkflow.Select(t => t.TaskId).ToList(),
                    Dependencies = depsInWorkflow,
                    CompletedTaskIds = new HashSet<string>(tasksInWorkflow.Where(t => t.Status == Nova.Platform.Contracts.TaskStatus.Completed).Select(t => t.TaskId)),
                    FailedTaskIds = new HashSet<string>(tasksInWorkflow.Where(t => t.Status == Nova.Platform.Contracts.TaskStatus.Failed).Select(t => t.TaskId))
                };
                _dependencyGraphs[workflowId] = graph;

                foreach (var task in tasksInWorkflow)
                {
                    if (IsTerminalStatus(task.Status))
                    {
                        continue;
                    }

                    var taskId = task.TaskId;
                    _taskStatuses[taskId] = new TaskScheduleStatus
                    {
                        TaskId = taskId,
                        Status = task.Status,
                        DependenciesSatisfied = graph.Dependencies.TryGetValue(taskId, out var deps) ? deps.All(d => graph.CompletedTaskIds.Contains(d)) : true,
                        Outcome = MapStatusToOutcome(task.Status)
                    };

                    _taskExecutionStates[taskId] = new TaskExecutionState
                    {
                        TaskId = taskId,
                        Status = task.Status,
                        RetryCount = 0,
                        CreatedUtc = task.CreatedUtc
                    };

                    // Persist a recovery record so the interrupted task is durably tracked across restarts.
                    var recoveryRecord = new RecoveryRecord(
                        Guid.NewGuid().ToString("N"),
                        taskId,
                        DateTimeOffset.UtcNow,
                        $"Task {taskId} was in non-terminal status {task.Status} at shutdown.",
                        RecoveryResolution.Restored,
                        $"workflow={workflowId}");
                    _ = _storage.CreateRecoveryRecordAsync(recoveryRecord, cancellationToken);
                }
            }

            // Resume execution of recovered workflows so unfinished tasks
            // continue automatically after a restart instead of staying frozen.
            foreach (var workflowId in workflowTasks.Keys)
            {
                _ = ExecuteWorkflowAsync(workflowId, cancellationToken);
            }

            _logger.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                "Nova.Autopilot.Services.Scheduling",
                "TaskScheduler",
                Severity.Information,
                "RecoveryComplete",
                $"Recovered {workflowTasks.Count} workflows and {_taskStatuses.Count} non-terminal tasks from storage.",
                string.Empty));
        }
    }

    // ========================================================================
    // Internal record types
    // ========================================================================

    internal record TaskExecutionState
    {
        public string TaskId { get; init; } = string.Empty;
        public Nova.Platform.Contracts.TaskStatus Status { get; init; }
        public int RetryCount { get; init; }
        public DateTimeOffset? StartedUtc { get; init; }
        public DateTimeOffset? CompletedUtc { get; init; }
        public DateTimeOffset CreatedUtc { get; init; }
    }

    internal record DependencyGraph
    {
        public string WorkflowId { get; init; } = string.Empty;
        public List<string> TaskIds { get; init; } = new();
        public Dictionary<string, List<string>> Dependencies { get; init; } = new();
        public HashSet<string> CompletedTaskIds { get; init; } = new();
        public HashSet<string> FailedTaskIds { get; init; } = new();
    }

    internal record TaskExecutionResult
    {
        public string TaskId { get; init; } = string.Empty;
        public bool Succeeded { get; init; }
        public string? ErrorMessage { get; init; }
        public int RepairCycles { get; init; }
    }
}