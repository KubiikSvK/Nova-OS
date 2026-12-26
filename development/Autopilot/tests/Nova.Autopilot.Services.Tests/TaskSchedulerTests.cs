using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Nova.Autopilot.Services.Agents;
using Nova.Autopilot.Services.Orchestration;
using Nova.Autopilot.Services.Planning;
using Nova.Autopilot.Services.Scheduling;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using TaskScheduler = Nova.Autopilot.Services.Scheduling.TaskScheduler;
using PlatformTaskStatus = Nova.Platform.Contracts.TaskStatus;

namespace Nova.Autopilot.Services.Tests;

[TestClass]
public sealed class TaskSchedulerTests : IDisposable
{
    private const int TimeoutSeconds = 30;

    private TestHarness _harness = null!;
    private FakeAgentOrchestrator _orchestrator = null!;
    private TaskScheduler _scheduler = null!;
    private StubTaskPlanner _planner = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _harness = new TestHarness();
        await _harness.InitializeAsync();
        _planner = new StubTaskPlanner();
        _orchestrator = new FakeAgentOrchestrator((taskId, _) => Task.FromResult(Success(taskId)));
        _scheduler = new TaskScheduler(_planner, _orchestrator, _harness.Registry, _harness.Storage, _harness.Logger);
    }

    public void Dispose() => _harness.Dispose();

    private TaskScheduler BuildScheduler(FakeAgentOrchestrator orchestrator) =>
        new(_planner, orchestrator, _harness.Registry, _harness.Storage, _harness.Logger);

    [TestMethod]
    public async Task ScheduleAsync_WithValidPlan_ExecutesAllTasksInOrderAndPersistsResult()
    {
        var plan = CreatePlan(
            CreateTask("implement", AgentRole.Implementer),
            CreateTask("review", AgentRole.Reviewer, "implement"));

        var result = await _scheduler.ScheduleAsync(plan, CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.ErrorMessage);
        Assert.AreEqual(2, result.ScheduledTaskIds.Count);

        var statuses = await WaitForCompletionAsync(2);
        Assert.AreEqual(PlatformTaskStatus.Completed, statuses.Single(s => s.TaskId == "implement").Status);
        Assert.AreEqual(PlatformTaskStatus.Completed, statuses.Single(s => s.TaskId == "review").Status);

        var order = _orchestrator.ExecutedTaskIds;
        Assert.IsTrue(order.IndexOf("implement") < order.IndexOf("review"), $"Expected implement before review, got: {string.Join(", ", order)}");

        var stored = await _harness.Storage.GetTaskAsync("implement", CancellationToken.None);
        Assert.IsTrue(stored.IsSuccess, stored.Message);
        Assert.AreEqual(PlatformTaskStatus.Completed, stored.Value.Status);
    }

    [TestMethod]
    public async Task ScheduleAsync_WithEmptyTaskList_FailsWithoutCallingPlannerOrOrchestrator()
    {
        var plan = new WorkflowPlan
        {
            WorkflowId = Guid.NewGuid().ToString("N"),
            Goal = "Empty workflow",
            Tasks = new List<TaskDefinition>(),
            Dependencies = new Dictionary<string, List<string>>()
        };

        var result = await _scheduler.ScheduleAsync(plan, CancellationToken.None);

        Assert.IsFalse(result.IsSuccess);
        StringAssert.Contains(result.ErrorMessage, "must contain at least one task");
        Assert.IsFalse(_planner.ValidateCalled);
        Assert.AreEqual(0, _orchestrator.ExecutedTaskIds.Count);
    }

    [TestMethod]
    public async Task ScheduleAsync_WithInvalidPlan_FailsAndJoinsValidationErrors()
    {
        _planner.ValidationResult = new PlanValidationResult
        {
            IsValid = false,
            Errors = new List<string> { "error one", "error two" }
        };

        var plan = CreatePlan(CreateTask("implement"));

        var result = await _scheduler.ScheduleAsync(plan, CancellationToken.None);

        Assert.IsFalse(result.IsSuccess);
        StringAssert.Contains(result.ErrorMessage, "error one");
        StringAssert.Contains(result.ErrorMessage, "error two");
        StringAssert.Contains(result.ErrorMessage, "; ");
        Assert.AreEqual(0, _orchestrator.ExecutedTaskIds.Count);
    }

    [TestMethod]
    public async Task ScheduleAsync_WhenTaskCreationFails_ReturnsFailureWithPartialSchedule()
    {
        var storage = new Mock<IStorage>();
        storage.Setup(s => s.CreateTaskAsync(It.IsAny<TaskRecord>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(ErrorCodes.StorageFailed, "disk full"));

        var scheduler = new TaskScheduler(_planner, _orchestrator, _harness.Registry, storage.Object, _harness.Logger);

        var result = await scheduler.ScheduleAsync(CreatePlan(CreateTask("implement")), CancellationToken.None);

        Assert.IsFalse(result.IsSuccess);
        StringAssert.Contains(result.ErrorMessage, "Failed to create task");
        Assert.AreEqual(0, _orchestrator.ExecutedTaskIds.Count);
    }

    [TestMethod]
    public async Task ScheduleAsync_ExecutesIndependentTasksInParallel()
    {
        var orchestrator = new FakeAgentOrchestrator(async (taskId, _) =>
        {
            await Task.Delay(500);
            return Success(taskId);
        });

        var scheduler = new TaskScheduler(_planner, orchestrator, _harness.Registry, _harness.Storage, _harness.Logger);
        var plan = CreatePlan(
            CreateTask("first"),
            CreateTask("second"));

        var result = await scheduler.ScheduleAsync(plan, CancellationToken.None);
        Assert.IsTrue(result.IsSuccess, result.ErrorMessage);

        var statuses = await WaitForCompletionAsync(scheduler, 2);
        Assert.AreEqual(PlatformTaskStatus.Completed, statuses.Single(s => s.TaskId == "first").Status);
        Assert.AreEqual(PlatformTaskStatus.Completed, statuses.Single(s => s.TaskId == "second").Status);
        Assert.IsTrue(orchestrator.MaxConcurrentExecutions >= 2,
            $"Expected at least 2 concurrent executions, observed {orchestrator.MaxConcurrentExecutions}.");
    }

    [TestMethod]
    public async Task ScheduleAsync_DependentTasksWaitForTheirDependencies()
    {
        var plan = CreatePlan(
            CreateTask("a"),
            CreateTask("b", dependencies: new[] { "a" }),
            CreateTask("c", dependencies: new[] { "b" }));

        var result = await _scheduler.ScheduleAsync(plan, CancellationToken.None);
        Assert.IsTrue(result.IsSuccess, result.ErrorMessage);

        var statuses = await WaitForCompletionAsync(3);
        foreach (var status in statuses)
        {
            Assert.AreEqual(PlatformTaskStatus.Completed, status.Status, status.TaskId);
        }

        var order = _orchestrator.ExecutedTaskIds;
        Assert.IsTrue(order.IndexOf("a") < order.IndexOf("b"), $"Expected a before b, got: {string.Join(", ", order)}");
        Assert.IsTrue(order.IndexOf("b") < order.IndexOf("c"), $"Expected b before c, got: {string.Join(", ", order)}");
    }

    [TestMethod]
    public async Task TaskThatFailsAfterRetries_FailsAndBlocksDependents()
    {
        var orchestrator = new FakeAgentOrchestrator((taskId, _) => Task.FromResult(
            string.Equals(taskId, "a", StringComparison.Ordinal)
                ? Failure(taskId, "agent crashed")
                : Success(taskId)));
        _scheduler = BuildScheduler(orchestrator);

        var plan = CreatePlan(
            CreateTask("a"),
            CreateTask("b", dependencies: new[] { "a" }));

        var result = await _scheduler.ScheduleAsync(plan, CancellationToken.None);
        Assert.IsTrue(result.IsSuccess, result.ErrorMessage);

        var statuses = await WaitForCompletionAsync(2, TimeSpan.FromSeconds(60));

        Assert.AreEqual(PlatformTaskStatus.Failed, statuses.Single(s => s.TaskId == "a").Status);
        Assert.AreEqual(PlatformTaskStatus.Failed, statuses.Single(s => s.TaskId == "b").Status);
        Assert.AreEqual(3, orchestrator.CallCountFor("a"), "Expected one initial run plus two retries.");
        Assert.AreEqual(0, orchestrator.CallCountFor("b"), "Dependent must not run when its dependency failed.");
    }

    [TestMethod]
    public async Task TaskThatSucceedsAfterRetry_Completes()
    {
        var attempts = new ConcurrentDictionary<string, int>();

        _orchestrator = new FakeAgentOrchestrator(async (taskId, _) =>
        {
            var count = attempts.AddOrUpdate(taskId, 1, (_, old) => old + 1);
            if (count == 1)
            {
                return Failure(taskId, "transient failure");
            }

            return Success(taskId);
        });
        _scheduler = BuildScheduler(_orchestrator);

        var plan = CreatePlan(CreateTask("solo"));

        var result = await _scheduler.ScheduleAsync(plan, CancellationToken.None);
        Assert.IsTrue(result.IsSuccess, result.ErrorMessage);

        var statuses = await WaitForCompletionAsync(1);
        Assert.AreEqual(PlatformTaskStatus.Completed, statuses.Single(s => s.TaskId == "solo").Status,
            $"calls={_orchestrator.CallCountFor("solo")}, executed=[{string.Join(",", _orchestrator.ExecutedTaskIds)}]" +
            Environment.NewLine + string.Join(Environment.NewLine, _harness.Logger.Events.Select(e => $"{e.Severity} {e.Message}")));
        Assert.AreEqual(2, _orchestrator.CallCountFor("solo"));
    }

    [TestMethod]
    public async Task TaskSucceedsAfterRetry_AndDependentRuns()
    {
        var attempts = new ConcurrentDictionary<string, int>();

        _orchestrator = new FakeAgentOrchestrator(async (taskId, _) =>
        {
            var count = attempts.AddOrUpdate(taskId, 1, (_, old) => old + 1);
            if (taskId == "a" && count == 1)
            {
                return Failure(taskId, "transient failure");
            }

            return Success(taskId);
        });
        _scheduler = BuildScheduler(_orchestrator);

        var plan = CreatePlan(
            CreateTask("a"),
            CreateTask("b", dependencies: new[] { "a" }));

        var result = await _scheduler.ScheduleAsync(plan, CancellationToken.None);
        Assert.IsTrue(result.IsSuccess, result.ErrorMessage);

        var statuses = await WaitForCompletionAsync(2, TimeSpan.FromSeconds(60));
        Assert.AreEqual(PlatformTaskStatus.Completed, statuses.Single(s => s.TaskId == "a").Status);
        Assert.AreEqual(PlatformTaskStatus.Completed, statuses.Single(s => s.TaskId == "b").Status);
        Assert.AreEqual(2, _orchestrator.CallCountFor("a"));
        Assert.AreEqual(1, _orchestrator.CallCountFor("b"));
        Assert.IsTrue(_orchestrator.ExecutedTaskIds.IndexOf("a") < _orchestrator.ExecutedTaskIds.IndexOf("b"));
    }

    [TestMethod]
    public async Task CancelTaskAsync_UnknownTask_ReturnsNotFound()
    {
        var result = await _scheduler.CancelTaskAsync("missing", CancellationToken.None);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(ErrorCodes.NotFound, result.ErrorCode);
        StringAssert.Contains(result.Message, "missing");
    }

    [TestMethod]
    public async Task CancelTaskAsync_CancelsRunningTask()
    {
        var orchestrator = new FakeAgentOrchestrator(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return Success("long");
        });

        var scheduler = new TaskScheduler(_planner, orchestrator, _harness.Registry, _harness.Storage, _harness.Logger);

        var result = await scheduler.ScheduleAsync(CreatePlan(CreateTask("long")), CancellationToken.None);
        Assert.IsTrue(result.IsSuccess, result.ErrorMessage);

        await WaitUntilAsync(() => orchestrator.ExecutedTaskIds.Contains("long"), TimeSpan.FromSeconds(10));

        var cancelResult = await scheduler.CancelTaskAsync("long", CancellationToken.None);
        Assert.IsTrue(cancelResult.IsSuccess, cancelResult.Message);

        var statuses = await WaitForCompletionAsync(scheduler, 1, TimeSpan.FromSeconds(10));
        Assert.AreEqual(PlatformTaskStatus.Cancelled, statuses.Single(s => s.TaskId == "long").Status);
    }

    [TestMethod]
    public async Task RecoverFromStorageAsync_RestoresNonTerminalTasksAndSkipsTerminalOnes()
    {
        var now = DateTimeOffset.UtcNow;
        var queued = new TaskRecord("recovered-1", "corr-1", PlatformTaskStatus.Queued, AgentRole.Implementer, "Queued task", "", null, now, now, "workflow-1");
        var done = new TaskRecord("done-1", "corr-2", PlatformTaskStatus.Completed, AgentRole.Implementer, "Done task", "", null, now, now, "workflow-1");

        Assert.IsTrue((await _harness.Storage.CreateTaskAsync(queued, CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await _harness.Storage.CreateTaskAsync(done, CancellationToken.None)).IsSuccess);

        var orchestrator = new FakeAgentOrchestrator((taskId, _) => Task.FromResult(Success(taskId)));
        var scheduler = new TaskScheduler(_planner, orchestrator, _harness.Registry, _harness.Storage, _harness.Logger);

        await scheduler.RecoverFromStorageAsync(CancellationToken.None);

        // Recovery resumes execution: the Queued task is picked up and completed.
        var completedStatus = await WaitUntilAsync(
            () => scheduler.GetTaskStatusAsync("recovered-1").Result.Status == PlatformTaskStatus.Completed,
            TimeSpan.FromSeconds(10));
        Assert.IsTrue(completedStatus, "recovered-1 should transition to Completed after recovery resumes execution.");

        var statuses = await scheduler.GetAllTaskStatusesAsync();
        Assert.AreEqual(1, statuses.Count);
        Assert.AreEqual("recovered-1", statuses[0].TaskId);
        Assert.AreEqual(PlatformTaskStatus.Completed, statuses[0].Status);
        Assert.AreEqual(1, orchestrator.ExecutedTaskIds.Count);
        Assert.AreEqual("recovered-1", orchestrator.ExecutedTaskIds[0]);

        // Terminal task was not re-executed.
        Assert.DoesNotContain("done-1", orchestrator.ExecutedTaskIds);
    }

    [TestMethod]
    public async Task RecoverFromStorageAsync_PersistsRecoveryRecords()
    {
        var now = DateTimeOffset.UtcNow;
        var queued = new TaskRecord("recovered-2", "corr-3", PlatformTaskStatus.Queued, AgentRole.Implementer, "Queued task", "", null, now, now, "workflow-2");
        var failed = new TaskRecord("failed-1", "corr-4", PlatformTaskStatus.Failed, AgentRole.Implementer, "Failed task", "", null, now, now, "workflow-2");
        var cancelled = new TaskRecord("cancelled-1", "corr-5", PlatformTaskStatus.Cancelled, AgentRole.Implementer, "Cancelled task", "", null, now, now, "workflow-2");

        Assert.IsTrue((await _harness.Storage.CreateTaskAsync(queued, CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await _harness.Storage.CreateTaskAsync(failed, CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await _harness.Storage.CreateTaskAsync(cancelled, CancellationToken.None)).IsSuccess);

        var orchestrator = new FakeAgentOrchestrator((taskId, _) => Task.FromResult(Success(taskId)));
        var scheduler = new TaskScheduler(_planner, orchestrator, _harness.Registry, _harness.Storage, _harness.Logger);

        await scheduler.RecoverFromStorageAsync(CancellationToken.None);

        // The recovered Queued task is resumed and completed.
        var completedStatus = await WaitUntilAsync(
            () => scheduler.GetTaskStatusAsync("recovered-2").Result.Status == PlatformTaskStatus.Completed,
            TimeSpan.FromSeconds(10));
        Assert.IsTrue(completedStatus, "recovered-2 should transition to Completed after recovery resumes execution.");

        var statuses = await scheduler.GetAllTaskStatusesAsync();
        Assert.AreEqual(1, statuses.Count);
        Assert.AreEqual("recovered-2", statuses[0].TaskId);
        Assert.AreEqual(PlatformTaskStatus.Completed, statuses[0].Status);
        Assert.AreEqual(1, orchestrator.ExecutedTaskIds.Count);
        Assert.AreEqual("recovered-2", orchestrator.ExecutedTaskIds[0]);

        // Verify recovery records were persisted to SQLite
        var recoveryResult = await _harness.Storage.GetRecoveryRecordsAsync(CancellationToken.None);
        Assert.IsTrue(recoveryResult.IsSuccess);
        var recoveryRecords = recoveryResult.Value;
        Assert.AreEqual(1, recoveryRecords.Count);
        Assert.AreEqual("recovered-2", recoveryRecords[0].TaskId);
        Assert.AreEqual(RecoveryResolution.Restored, recoveryRecords[0].Resolution);
    }

    private async Task<IReadOnlyList<TaskScheduleStatus>> WaitForCompletionAsync(int expectedTaskCount)
        => await WaitForCompletionAsync(_scheduler, expectedTaskCount, TimeSpan.FromSeconds(TimeoutSeconds));

    private async Task<IReadOnlyList<TaskScheduleStatus>> WaitForCompletionAsync(TaskScheduler scheduler, int expectedTaskCount)
        => await WaitForCompletionAsync(scheduler, expectedTaskCount, TimeSpan.FromSeconds(TimeoutSeconds));

    private async Task<IReadOnlyList<TaskScheduleStatus>> WaitForCompletionAsync(int expectedTaskCount, TimeSpan timeout)
        => await WaitForCompletionAsync(_scheduler, expectedTaskCount, timeout);

    private async Task<IReadOnlyList<TaskScheduleStatus>> WaitForCompletionAsync(
        TaskScheduler scheduler,
        int expectedTaskCount,
        TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            var statuses = await scheduler.GetAllTaskStatusesAsync();
            if (statuses.Count == expectedTaskCount && statuses.All(s => IsTerminal(s.Status)))
            {
                return statuses;
            }

            await Task.Delay(20);
        }

        var final = await scheduler.GetAllTaskStatusesAsync();
        throw new TimeoutException(
            $"Workflow did not complete within {timeout}. Statuses: {string.Join(", ", final.Select(s => $"{s.TaskId}={s.Status}"))}");
    }

    private static bool IsTerminal(PlatformTaskStatus status)
        => status is PlatformTaskStatus.Completed or PlatformTaskStatus.Failed
            or PlatformTaskStatus.Cancelled or PlatformTaskStatus.Escalated;

    private async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(20);
        }

        throw new TimeoutException("Condition was not met within the timeout.");
    }

    private static async Task<bool> WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow.Add(timeout);
        while (DateTimeOffset.UtcNow < deadline)
        {
            if (condition()) return true;
            await Task.Delay(50);
        }
        return false;
    }

    private static WorkflowPlan CreatePlan(params TaskDefinition[] tasks)
    {
        var dependencies = new Dictionary<string, List<string>>();
        foreach (var task in tasks)
        {
            if (task.Dependencies.Count > 0)
            {
                dependencies[task.TaskId] = new List<string>(task.Dependencies);
            }
        }

        return new WorkflowPlan
        {
            WorkflowId = Guid.NewGuid().ToString("N"),
            Goal = "Test workflow",
            Tasks = tasks.ToList(),
            Dependencies = dependencies,
            Priority = 1
        };
    }

    private static TaskDefinition CreateTask(string taskId, AgentRole? role = null, params string[] dependencies)
        => new()
        {
            TaskId = taskId,
            Description = $"Task {taskId}",
            Role = role ?? AgentRole.Implementer,
            Dependencies = dependencies.ToList()
        };

    private static OrchestrationResult Success(string taskId) => new(taskId, true, 0, null);

    private static OrchestrationResult Failure(string taskId, string message) => new(taskId, false, 0, message);

    private sealed class StubTaskPlanner : ITaskPlanner
    {
        public PlanValidationResult ValidationResult { get; set; } = new() { IsValid = true };
        public bool ValidateCalled { get; private set; }

        public Task<WorkflowPlan> PlanAsync(string complexTask, string context, CancellationToken cancellationToken = default)
            => Task.FromResult(new WorkflowPlan { Goal = complexTask });

        public Task<PlanValidationResult> ValidatePlanAsync(WorkflowPlan workflowPlan, CancellationToken cancellationToken = default)
        {
            ValidateCalled = true;
            return Task.FromResult(ValidationResult);
        }

        public Task<TaskDefinition> ConvertToTaskDefinitionAsync(
            WorkflowPlan workflowPlan,
            string? taskId = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new TaskDefinition { TaskId = taskId ?? workflowPlan.Tasks[0].TaskId });
    }

    private sealed class FakeAgentOrchestrator : IAgentOrchestrator
    {
        private readonly Func<string, CancellationToken, Task<OrchestrationResult>> _handler;
        private readonly object _gate = new();
        private int _active;
        private int _maxActive;
        private readonly Dictionary<string, int> _callCounts = new();

        public FakeAgentOrchestrator(Func<string, CancellationToken, Task<OrchestrationResult>> handler)
            => _handler = handler;

        public List<string> ExecutedTaskIds { get; } = new();

        public int MaxConcurrentExecutions => Volatile.Read(ref _maxActive);

        public int CallCountFor(string taskId)
        {
            lock (_gate)
            {
                return _callCounts.TryGetValue(taskId, out var count) ? count : 0;
            }
        }

        public async Task<OrchestrationResult> ExecuteTaskAsync(
            string taskId,
            string prompt,
            string workingDirectory,
            CancellationToken cancellationToken = default)
        {
            lock (_gate)
            {
                ExecutedTaskIds.Add(taskId);
                _callCounts[taskId] = CallCountFor(taskId) + 1;
                _active++;
                if (_active > _maxActive)
                {
                    _maxActive = _active;
                }
            }

            try
            {
                return await _handler(taskId, cancellationToken);
            }
            finally
            {
                lock (_gate)
                {
                    _active--;
                }
            }
        }
    }
}
