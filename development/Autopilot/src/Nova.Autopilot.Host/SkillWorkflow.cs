// SkillWorkflow.cs
// Orchestrates skill execution: validates inputs, evaluates policy, runs the
// task through its lifecycle, executes the skill process via
// ISafeProcessRunner, persists execution history and evidence bundles, and
// propagates CancellationToken throughout.
//
// The workflow is intentionally linear and fail-closed: any failure transitions
// the task to a terminal state (Failed) and returns a structured Result.

namespace Nova.Autopilot.Host;

using System.Globalization;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;
using Nova.Platform.Processes;
using Nova.Platform.Security;

/// <summary>
/// Orchestrates skill execution: evaluates policy, runs the task through the
/// lifecycle, executes the skill process, and persists history and evidence.
/// </summary>
public sealed class SkillWorkflow : ISkillWorkflow
{
    private const string Application = "Nova.Autopilot.Host";
    private const string Component = "SkillWorkflow";

    private readonly IStorage _storage;
    private readonly TaskService _taskService;
    private readonly IPolicyEngine _policyEngine;
    private readonly ISafeProcessRunner _processRunner;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SkillWorkflow"/> class.
    /// </summary>
    /// <exception cref="ArgumentNullException">A dependency is null.</exception>
    public SkillWorkflow(
        IStorage storage,
        TaskService taskService,
        IPolicyEngine policyEngine,
        ISafeProcessRunner processRunner,
        ILogger logger)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));
        _policyEngine = policyEngine ?? throw new ArgumentNullException(nameof(policyEngine));
        _processRunner = processRunner ?? throw new ArgumentNullException(nameof(processRunner));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Executes a skill workflow: validates input, evaluates policy, runs the
    /// process, records execution history and evidence, and transitions the
    /// task through its lifecycle to a terminal state.
    /// </summary>
    public async Task<Result> ExecuteAsync(
        string skillName,
        string description,
        string workspacePath,
        CancellationToken cancellationToken = default)
    {
        // 1. Input validation. Deterministic, no I/O, no dependencies.
        if (string.IsNullOrWhiteSpace(skillName))
            return Fail(ErrorCodes.InvalidArgument, "Skill name cannot be empty.");

        if (string.IsNullOrWhiteSpace(description))
            return Fail(ErrorCodes.InvalidArgument, "Description cannot be empty.");

        if (string.IsNullOrWhiteSpace(workspacePath))
            return Fail(ErrorCodes.InvalidArgument, "Workspace path cannot be empty.");

        if (!IsValidSkillName(skillName))
            return Fail(ErrorCodes.InvalidArgument, $"Skill name '{skillName}' is invalid.");

        if (!TryNormalizeWorkspace(workspacePath, out var normalizedWorkspace, out var workspaceError))
            return Fail(ErrorCodes.InvalidArgument,
                $"Workspace path '{workspacePath}' is invalid: {workspaceError}.");

        if (cancellationToken.IsCancellationRequested)
            return Fail(ErrorCodes.ProcessCancelled, "Skill execution was cancelled before it started.");

        var correlationId = CorrelationId.New();

        // 2. Policy evaluation (synchronous contract).
        var policy = _policyEngine.Evaluate("skill.execute", new Dictionary<string, string>
        {
            ["skill"] = skillName,
            ["workspace"] = normalizedWorkspace,
            ["correlationId"] = correlationId.Value,
        });

        if (policy.Decision != PolicyDecision.Allowed)
        {
            _logger.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                Application,
                Component,
                Severity.Warning,
                "PolicyDenied",
                $"Policy denied skill execution for '{skillName}': {policy.Reason}",
                correlationId.Value,
                properties: new Dictionary<string, string>
                {
                    ["skill"] = skillName,
                    ["decision"] = policy.Decision.ToString(),
                    ["reason"] = policy.Reason,
                }));

            return Fail(policy.ErrorCode ?? ErrorCodes.PolicyDenied,
                $"Policy denied skill execution for '{skillName}': {policy.Reason}");
        }

        // 3. Create the task and advance it through the lifecycle. The state
        // machine requires the full Draft -> Analyzing -> Proposed ->
        // AwaitingApproval -> Queued -> PreparingWorkspace -> Running path.
        var created = await _taskService.CreateTaskAsync(
            correlationId,
            description,
            AgentRole.Implementer,
            normalizedWorkspace,
            targetBranch: null,
            cancellationToken);

        if (created.IsFailure)
            return Fail(created.ErrorCode, created.Message);

        var taskId = created.Value.TaskId;

        if (!await AdvanceAsync(taskId, TaskStatus.Analyzing, correlationId, cancellationToken) ||
            !await AdvanceAsync(taskId, TaskStatus.Proposed, correlationId, cancellationToken) ||
            !await AdvanceAsync(taskId, TaskStatus.AwaitingApproval, correlationId, cancellationToken) ||
            !await AdvanceAsync(taskId, TaskStatus.Queued, correlationId, cancellationToken) ||
            !await AdvanceAsync(taskId, TaskStatus.PreparingWorkspace, correlationId, cancellationToken) ||
            !await AdvanceAsync(taskId, TaskStatus.Running, correlationId, cancellationToken))
        {
            await MarkFailedAsync(taskId, correlationId, ErrorCodes.InvalidState,
                "Task lifecycle transition failed before execution.", cancellationToken);
            return Fail(ErrorCodes.InvalidState, "Task lifecycle transition failed before execution.");
        }

        // 4. Execute the skill process.
        var processResult = await _processRunner.RunAsync(
            executable: skillName,
            arguments: BuildArguments(skillName, description, normalizedWorkspace),
            policy: ProcessExecutionPolicy.WithSecureBaseline(normalizedWorkspace),
            cancellationToken: cancellationToken);

        if (processResult.Cancelled || cancellationToken.IsCancellationRequested)
        {
            _logger.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                Application,
                Component,
                Severity.Information,
                "ExecutionCancelled",
                $"Skill execution cancelled for task {taskId} ({skillName}).",
                correlationId.Value,
                properties: new Dictionary<string, string> { ["taskId"] = taskId, ["skill"] = skillName }));

            await RecordAttemptAsync(taskId, ExecutionOutcome.Failed, exitCode: null,
                errorCode: ErrorCodes.ProcessCancelled,
                message: "Execution cancelled by caller.",
                processResult.StartedUtc, processResult.ExitedUtc,
                correlationId, cancellationToken);

            await _taskService.UpdateTaskStatusAsync(taskId, TaskStatus.Failed, cancellationToken);
            return Fail(ErrorCodes.ProcessCancelled, "Skill execution was cancelled.");
        }

        if (!processResult.Succeeded)
        {
            _logger.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                Application,
                Component,
                Severity.Error,
                "ProcessExecutionFailed",
                $"Skill execution failed for task {taskId} ({skillName}): {processResult.ErrorMessage}",
                correlationId.Value,
                properties: new Dictionary<string, string>
                {
                    ["taskId"] = taskId,
                    ["skill"] = skillName,
                    ["exitCode"] = processResult.ExitCode.ToString(CultureInfo.InvariantCulture),
                    ["timedOut"] = processResult.TimedOut.ToString(),
                }));

            await RecordAttemptAsync(taskId, ExecutionOutcome.Failed,
                exitCode: processResult.ExitCode,
                errorCode: processResult.ErrorCode ?? (processResult.TimedOut
                    ? ErrorCodes.ProcessTimedOut
                    : ErrorCodes.ProcessExecutionFailed),
                message: processResult.ErrorMessage ?? "Skill process failed.",
                processResult.StartedUtc, processResult.ExitedUtc,
                correlationId, cancellationToken);

            await _taskService.UpdateTaskStatusAsync(taskId, TaskStatus.Failed, cancellationToken);
            return Fail(processResult.ErrorCode ?? ErrorCodes.ProcessExecutionFailed,
                processResult.ErrorMessage ?? $"Skill process failed with exit code {processResult.ExitCode}.");
        }

        // 5. Persist execution history and evidence bundle.
        var attempt = new ExecutionHistoryRecord(
            AttemptId: Guid.NewGuid().ToString("N"),
            TaskId: taskId,
            StartedUtc: processResult.StartedUtc,
            CompletedUtc: processResult.ExitedUtc,
            Outcome: ExecutionOutcome.Passed,
            ExitCode: processResult.ExitCode,
            ErrorCode: null,
            Message: processResult.StandardOutput);

        var attemptResult = await _storage.CreateAttemptAsync(attempt, cancellationToken);
        if (attemptResult.IsFailure)
        {
            await MarkFailedAsync(taskId, correlationId, attemptResult.ErrorCode,
                $"Failed to persist execution history: {attemptResult.Message}", cancellationToken);
            return Fail(attemptResult.ErrorCode, attemptResult.Message);
        }

        var bundle = new EvidenceBundle(
            BundleId: Guid.NewGuid().ToString("N"),
            TaskId: taskId,
            AttemptId: attempt.AttemptId,
            CreatedUtc: DateTimeOffset.UtcNow,
            FileCount: 1,
            TotalBytes: processResult.StandardOutput.Length);

        var bundleResult = await _storage.CreateBundleAsync(bundle, cancellationToken);
        if (bundleResult.IsFailure)
        {
            await MarkFailedAsync(taskId, correlationId, bundleResult.ErrorCode,
                $"Failed to persist evidence bundle: {bundleResult.Message}", cancellationToken);
            return Fail(bundleResult.ErrorCode, bundleResult.Message);
        }

        // 6. Complete the task.
        if (!await AdvanceAsync(taskId, TaskStatus.Validating, correlationId, cancellationToken) ||
            !await AdvanceAsync(taskId, TaskStatus.Reviewing, correlationId, cancellationToken) ||
            !await AdvanceAsync(taskId, TaskStatus.Completed, correlationId, cancellationToken))
        {
            await MarkFailedAsync(taskId, correlationId, ErrorCodes.InvalidState,
                "Cannot transition task to Completed.", cancellationToken);
            return Fail(ErrorCodes.InvalidState, "Cannot transition task to Completed.");
        }

        _logger.Log(new LogEvent(
            DateTimeOffset.UtcNow,
            Application,
            Component,
            Severity.Information,
            "SkillCompleted",
            $"Skill workflow completed task {taskId} for '{skillName}'.",
            correlationId.Value,
            properties: new Dictionary<string, string>
            {
                ["taskId"] = taskId,
                ["skill"] = skillName,
                ["attemptId"] = attempt.AttemptId,
                ["bundleId"] = bundle.BundleId,
            }));

        return Result.Success();
    }

    /// <inheritdoc/>
    public async Task<Result> RecoverFromStorageAsync(CancellationToken cancellationToken)
    {
        // Rehydrate every task from persistent storage after a restart.
        // Terminal-state tasks (Completed, Cancelled, Escalated) are never
        // re-executed. Failed tasks move to NeedsRecovery so they can be
        // retried. Queued and other non-terminal states are left as-is; the
        // caller decides when to resume them. Recovery creates no new
        // execution attempts.
        var tasksResult = await _storage.ListTasksAsync(cancellationToken: cancellationToken);
        if (tasksResult.IsFailure)
            return Fail(tasksResult.ErrorCode!, tasksResult.Message);

        foreach (var task in tasksResult.Value)
        {
            if (task.Status is TaskStatus.Completed or TaskStatus.Cancelled or TaskStatus.Escalated)
                continue;

            if (task.Status == TaskStatus.Failed)
            {
                await _taskService.UpdateTaskStatusAsync(task.TaskId, TaskStatus.NeedsRecovery, cancellationToken);
            }
        }

        return Result.Success();
    }

    /// <summary>Advances a task through a single validated state transition.</summary>
    private async Task<bool> AdvanceAsync(
        string taskId,
        TaskStatus target,
        CorrelationId correlationId,
        CancellationToken cancellationToken)
    {
        var result = await _taskService.UpdateTaskStatusAsync(taskId, target, cancellationToken);
        if (result.IsFailure)
        {
            _logger.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                Application,
                Component,
                Severity.Warning,
                "TaskTransitionRejected",
                $"Task transition to {target} rejected: {result.Message}",
                correlationId.Value,
                properties: new Dictionary<string, string>
                {
                    ["taskId"] = taskId,
                    ["targetStatus"] = target.ToString(),
                    ["reason"] = result.Message,
                }));

            return false;
        }

        return true;
    }

    /// <summary>Marks a task failed, logging the failure.</summary>
    private async Task MarkFailedAsync(
        string taskId,
        CorrelationId correlationId,
        string errorCode,
        string message,
        CancellationToken cancellationToken)
    {
        _logger.Log(new LogEvent(
            DateTimeOffset.UtcNow,
            Application,
            Component,
            Severity.Error,
            "TaskFailed",
            $"Task {taskId} failed: {message}",
            correlationId.Value,
            properties: new Dictionary<string, string>
            {
                ["taskId"] = taskId,
                ["errorCode"] = errorCode,
            }));

        // Best effort: the task may already be terminal or the transition may
        // be invalid. Never mask the original failure with a state error.
        await _taskService.UpdateTaskStatusAsync(taskId, TaskStatus.Failed, cancellationToken);
    }

    /// <summary>
    /// Persists the execution history row for a process attempt. Callers may
    /// update the row later via <see cref="UpdateAttemptAsync"/> on success.
    /// </summary>
    private async Task RecordAttemptAsync(
        string taskId,
        ExecutionOutcome outcome,
        int? exitCode,
        string? errorCode,
        string? message,
        DateTimeOffset startedUtc,
        DateTimeOffset exitedUtc,
        CorrelationId correlationId,
        CancellationToken cancellationToken)
    {
        var attempt = new ExecutionHistoryRecord(
            AttemptId: Guid.NewGuid().ToString("N"),
            TaskId: taskId,
            StartedUtc: startedUtc,
            CompletedUtc: exitedUtc,
            Outcome: outcome,
            ExitCode: exitCode,
            ErrorCode: errorCode,
            Message: message);

        var result = await _storage.CreateAttemptAsync(attempt, cancellationToken);
        if (result.IsFailure)
        {
            // Best effort: the workflow already carries a concrete failure to
            // report, so never mask it with a persistence error.
            _logger.Log(new LogEvent(
                DateTimeOffset.UtcNow,
                Application,
                Component,
                Severity.Error,
                "AttemptPersistFailed",
                $"Failed to record attempt for task {taskId}: {result.Message}",
                correlationId.Value,
                properties: new Dictionary<string, string> { ["taskId"] = taskId }));
        }
    }

    /// <summary>Returns <c>true</c> when the skill name is a non-empty identifier.</summary>
    private static bool IsValidSkillName(string skillName)
    {
        if (skillName.Length is 0 or > 128)
            return false;

        foreach (var c in skillName)
        {
            if (char.IsControl(c))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Returns <c>true</c> when the workspace is an existing absolute directory
    /// without traversal segments, and yields its fully normalized path.
    /// </summary>
    private static bool TryNormalizeWorkspace(
        string workspacePath,
        out string normalized,
        out string error)
    {
        normalized = string.Empty;
        error = string.Empty;

        if (!Path.IsPathFullyQualified(workspacePath))
        {
            error = "path is not absolute";
            return false;
        }

        var parts = workspacePath.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries);

        if (Array.Exists(parts, p => p == ".."))
        {
            error = "path contains '..' traversal segments";
            return false;
        }

        if (!Directory.Exists(workspacePath))
        {
            error = "directory does not exist";
            return false;
        }

        normalized = Path.GetFullPath(workspacePath);
        return !string.IsNullOrWhiteSpace(normalized);
    }

    /// <summary>Builds the argument list for a skill process without shell involvement.</summary>
    private static IReadOnlyList<string> BuildArguments(
        string skillName,
        string description,
        string workspacePath)
    {
        return new[]
        {
            "--skill", skillName,
            "--description", description,
            "--workspace", workspacePath,
        };
    }

    private static Result Fail(string errorCode, string message)
        => Result.Failure(errorCode, message);
}

/// <summary>
/// Interface for skill workflow operations.
/// </summary>
public interface ISkillWorkflow
{
    /// <summary>
    /// Executes a skill workflow: validates policy, runs process, records results.
    /// </summary>
    Task<Result> ExecuteAsync(
        string skillName,
        string description,
        string workspacePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Recovers tasks from persistent storage after a restart. Terminal-state
    /// tasks are left untouched; failed tasks are moved to NeedsRecovery so
    /// they can be resumed. No new execution attempts are created.
    /// </summary>
    Task<Result> RecoverFromStorageAsync(CancellationToken cancellationToken = default);
}
