using Xunit;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;

namespace Nova.Autopilot.Storage.Tests;

public class SqliteStorageTests : IDisposable
{
    private readonly string _dbPath;
    private readonly SqliteStorage _storage;

    public SqliteStorageTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
        _storage = new SqliteStorage(_dbPath);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    public void Dispose()
    {
        _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
        try { File.Delete(_dbPath); [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        } catch { [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task MigrateAsync_CreatesTables()
    {
        var result = await _storage.MigrateAsync();
        Assert.True(result.IsSuccess, result.Message);

        Assert.True(await _storage.IsMigratedAsync());
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task CreateAndGetTask_RoundTrip()
    {
        await _storage.MigrateAsync();

        var record = new TaskRecord(
            "task-1", "corr-1", TaskStatus.Draft, AgentRole.Implementer,
            "Test task", @"C:\workspace\task-1", null,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

        var createResult = await _storage.CreateTaskAsync(record);
        Assert.True(createResult.IsSuccess, createResult.Message);

        var getResult = await _storage.GetTaskAsync("task-1");
        Assert.True(getResult.IsSuccess, getResult.Message);
        Assert.Equal("task-1", getResult.Value.TaskId);
        Assert.Equal("corr-1", getResult.Value.CorrelationId);
        Assert.Equal(TaskStatus.Draft, getResult.Value.Status);
        Assert.Equal(AgentRole.Implementer, getResult.Value.Role);
        Assert.Equal("Test task", getResult.Value.Description);
        Assert.Null(getResult.Value.TargetBranch);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task GetTask_Missing_ReturnsNotFound()
    {
        await _storage.MigrateAsync();

        var result = await _storage.GetTaskAsync("does-not-exist");
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.NotFound, result.ErrorCode);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task UpdateTaskStatus_ChangesStatus()
    {
        await _storage.MigrateAsync();

        var record = new TaskRecord(
            "task-2", "corr-2", TaskStatus.Draft, AgentRole.Implementer,
            "Status task", @"C:\workspace\task-2", null,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-2");
        await _storage.CreateTaskAsync(record);

        var updateResult = await _storage.UpdateTaskStatusAsync("task-2", TaskStatus.Implementing);
        Assert.True(updateResult.IsSuccess, updateResult.Message);

        var getResult = await _storage.GetTaskAsync("task-2");
        Assert.True(getResult.IsSuccess);
        Assert.Equal(TaskStatus.Implementing, getResult.Value.Status);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task UpdateTaskStatus_Missing_ReturnsNotFound()
    {
        await _storage.MigrateAsync();

        var result = await _storage.UpdateTaskStatusAsync("missing", TaskStatus.Completed);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.NotFound, result.ErrorCode);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task ListTasks_FiltersByStatus()
    {
        await _storage.MigrateAsync();

        await _storage.CreateTaskAsync(new TaskRecord("t-a", "c-a", TaskStatus.Draft, AgentRole.Implementer, "A", @"C:\w\a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-a"));
        await _storage.CreateTaskAsync(new TaskRecord("t-b", "c-b", TaskStatus.Ready, AgentRole.Implementer, "B", @"C:\w\b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-b"));
        await _storage.CreateTaskAsync(new TaskRecord("t-c", "c-c", TaskStatus.Draft, AgentRole.Reviewer, "C", @"C:\w\c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-c"));

        var draftsResult = await _storage.ListTasksAsync(TaskStatus.Draft);
        Assert.True(draftsResult.IsSuccess);
        Assert.Equal(2, draftsResult.Value!.Count);

        var readyResult = await _storage.ListTasksAsync(TaskStatus.Ready);
        Assert.True(readyResult.IsSuccess);
        Assert.Single(readyResult.Value!);

        var allResult = await _storage.ListTasksAsync();
        Assert.True(allResult.IsSuccess);
        Assert.Equal(3, allResult.Value!.Count);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task CreateAndGetAttempt_RoundTrip()
    {
        await _storage.MigrateAsync();

        await _storage.CreateTaskAsync(new TaskRecord("task-att", "c-att", TaskStatus.Draft, AgentRole.Implementer, "Attempt task", @"C:\w\att", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-att"));

        var started = DateTimeOffset.UtcNow;
        var attempt = new ExecutionHistoryRecord("attempt-1", "task-att", started, null, ExecutionOutcome.NotRun, null, null, null);
        var createResult = await _storage.CreateAttemptAsync(attempt);
        Assert.True(createResult.IsSuccess, createResult.Message);

        var attemptsResult = await _storage.ListAttemptsAsync("task-att");
        Assert.True(attemptsResult.IsSuccess);
        Assert.Single(attemptsResult.Value!);
        Assert.Equal("attempt-1", attemptsResult.Value![0].AttemptId);
        Assert.Equal(ExecutionOutcome.NotRun, attemptsResult.Value![0].Outcome);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task UpdateAttempt_ChangesOutcome()
    {
        await _storage.MigrateAsync();

        await _storage.CreateTaskAsync(new TaskRecord("task-att2", "c-att2", TaskStatus.Draft, AgentRole.Implementer, "Attempt2 task", @"C:\w\att2", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-att2"));
        await _storage.CreateAttemptAsync(new ExecutionHistoryRecord("attempt-2", "task-att2", DateTimeOffset.UtcNow, null, ExecutionOutcome.NotRun, null, null, null));

        var updateResult = await _storage.UpdateAttemptAsync("attempt-2", ExecutionOutcome.Passed, 0, null, "All good");
        Assert.True(updateResult.IsSuccess, updateResult.Message);

        var attemptsResult = await _storage.ListAttemptsAsync("task-att2");
        Assert.True(attemptsResult.IsSuccess);
        Assert.Single(attemptsResult.Value!);
        Assert.Equal(ExecutionOutcome.Passed, attemptsResult.Value![0].Outcome);
        Assert.Equal(0, attemptsResult.Value![0].ExitCode);
        Assert.Equal("All good", attemptsResult.Value![0].Message);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task UpdateAttempt_Missing_ReturnsNotFound()
    {
        await _storage.MigrateAsync();

        var result = await _storage.UpdateAttemptAsync("missing-attempt", ExecutionOutcome.Failed);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.NotFound, result.ErrorCode);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task CreateAndListEvidenceBundle_RoundTrip()
    {
        await _storage.MigrateAsync();

        await _storage.CreateTaskAsync(new TaskRecord("task-ev", "c-ev", TaskStatus.Draft, AgentRole.Implementer, "Ev task", @"C:\w\ev", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-ev"));
        await _storage.CreateAttemptAsync(new ExecutionHistoryRecord("attempt-ev", "task-ev", DateTimeOffset.UtcNow, null, ExecutionOutcome.NotRun, null, null, null));

        var bundle = new EvidenceBundle("bundle-1", "task-ev", "attempt-ev", DateTimeOffset.UtcNow, 3, 1024);
        var createResult = await _storage.CreateBundleAsync(bundle);
        Assert.True(createResult.IsSuccess, createResult.Message);

        var bundlesResult = await _storage.ListBundlesAsync("task-ev");
        Assert.True(bundlesResult.IsSuccess);
        Assert.Single(bundlesResult.Value!);
        Assert.Equal("bundle-1", bundlesResult.Value![0].BundleId);
        Assert.Equal(3, bundlesResult.Value![0].FileCount);
        Assert.Equal(1024, bundlesResult.Value![0].TotalBytes);
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task Storage_WithInvalidPath_ReturnsMigrationFailed()
    {
        var badStorage = new SqliteStorage(@"C:\Nonexistent\Deeply\Nested\Path\That\Does\Not\Exist\test.db");
        var result = await badStorage.MigrateAsync();
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.MigrationFailed, result.ErrorCode);
        await badStorage.DisposeAsync();
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task IsMigratedAsync_BeforeMigration_ReturnsFalse()
    {
        // No migration run yet.
        Assert.False(await _storage.IsMigratedAsync());
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task MigrateAsync_WhenAlreadyMigrated_ReturnsSuccessWithoutApplyingNewMigrations()
    {
        // Arrange
        var dbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
        await using var storage = new SqliteStorage(dbPath);

        // Act - first migration
        var result = await storage.MigrateAsync();
        Assert.True(result.IsSuccess, result.Message);
        Assert.True(await storage.IsMigratedAsync());

        // Act - second migration (should succeed without applying new migrations)
        var result2 = await storage.MigrateAsync();
        Assert.True(result2.IsSuccess, result2.Message);
        Assert.True(await storage.IsMigratedAsync());
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }

    [Fact]
    public async Task MigrateAsync_ExistingDatabase_StillWorks()
    {
        // Arrange - create fresh database and migrate
        var dbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
        await using var storage = new SqliteStorage(dbPath);

        var result = await storage.MigrateAsync();
        Assert.True(result.IsSuccess);
        Assert.True(await storage.IsMigratedAsync());

        // Now open the same database file with another storage instance and migrate again
        await using var storage2 = new SqliteStorage(dbPath);

        // Act - migrate again on existing database
        var result2 = await storage2.MigrateAsync();
        Assert.True(result2.IsSuccess);
        Assert.True(await storage2.IsMigratedAsync());
    [Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }
[Fact]
        public async Task RestartRecovery_WithDependenciesAndQueuedTasks()
        {
            // Arrange - create workflow with 3 tasks (A -> B -> C)
            await _storage.MigrateAsync();

            // Create tasks
            var taskA = new TaskRecord("task-a", "corr-a", TaskStatus.Draft, AgentRole.Implementer,
                "Task A", @"C:\workspace\task-a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskB = new TaskRecord("task-b", "corr-b", TaskStatus.Draft, AgentRole.Implementer,
                "Task B", @"C:\workspace\task-b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");
            var taskC = new TaskRecord("task-c", "corr-c", TaskStatus.Draft, AgentRole.Implementer,
                "Task C", @"C:\workspace\task-c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "wf-1");

            // Add dependencies
            await _storage.AddDependencyAsync("task-b", "task-a", "wf-1");
            await _storage.AddDependencyAsync("task-c", "task-b", "wf-1");

            // Create tasks
            await _storage.CreateTaskAsync(taskA);
            await _storage.CreateTaskAsync(taskB);
            await _storage.CreateTaskAsync(taskC);

            // Execute task A
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Implementing);
            await _storage.UpdateAttemptAsync("attempt-a", ExecutionOutcome.Passed, 0, null, "Task A succeeded");
            await _storage.UpdateTaskStatusAsync("task-a", TaskStatus.Completed);

            // Verify B and C are Queued
            var tasksResult = await _storage.ListTasksAsync(TaskStatus.Ready);
            Assert.True(tasksResult.IsSuccess);
            var tasks = tasksResult.Value!;
            Assert.Contains(tasks, t => t.TaskId == "task-b");
            Assert.Contains(tasks, t => t.TaskId == "task-c");

            // Dispose original storage and scheduler
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            File.Delete(_dbPath);

            // Create new storage instance on same DB file
            _storage = new SqliteStorage(_dbPath);

            // Invoke recovery
            var recoveryResult = await _storage.RecoverFromStorageAsync();
            Assert.True(recoveryResult.IsSuccess);

            // Verify recovery record was created
            var recordsResult = await _storage.GetRecoveryRecordsAsync();
            Assert.True(recordsResult.IsSuccess);
            var records = recordsResult.Value!;
            Assert.Single(records);
            Assert.Equal(RecoveryResolution.Restored, records[0].Resolution);

            // Verify task A is Completed (not re-executed)
            var taskAStatus = await _storage.GetTaskAsync("task-a");
            Assert.True(taskAStatus.IsSuccess);
            Assert.Equal(TaskStatus.Completed, taskAStatus.Value!.Status);

            // Verify tasks B and C are in Implementing status
            var readyTasksResult = await _storage.ListTasksAsync(TaskStatus.Implementing);
            Assert.True(readyTasksResult.IsSuccess);
            var readyTasks = readyTasksResult.Value!;
            Assert.Contains(readyTasks, t => t.TaskId == "task-b");
            Assert.Contains(readyTasks, t => t.TaskId == "task-c");

            // Wait for tasks to complete in order
            var orchestrator = new DeterministicOrchestrator();
            await _storage.ExecuteWorkflowAsync("wf-1", orchestrator);

            // Verify B completed before C started
            Assert.Equal(2, orchestrator.ExecutedTaskIds.Count);
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-b");
            Assert.Contains(orchestrator.ExecutedTaskIds, id => id == "task-c");
            Assert.True(orchestrator.OrderedExecutions[0] == "task-b");
            Assert.True(orchestrator.OrderedExecutions[1] == "task-c");

            // Verify no duplicate execution
            var recovery2Result = await _storage.RecoverFromStorageAsync();
            Assert.True(recovery2Result.IsSuccess);
            var records2Result = await _storage.GetRecoveryRecordsAsync();
            Assert.True(records2Result.IsSuccess);
            var records2 = records2Result.Value!;
            Assert.Single(records2);
            Assert.Equal(RecoveryResolution.Restored, records2[0].Resolution);

            // Verify no duplicate tasks in history
            var attemptsResult = await _storage.ListAttemptsAsync("task-b");
            Assert.True(attemptsResult.IsSuccess);
            Assert.Single(attemptsResult.Value!);
            var attemptB = attemptsResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptB.Outcome);

            var attemptsCResult = await _storage.ListAttemptsAsync("task-c");
            Assert.True(attemptsCResult.IsSuccess);
            Assert.Single(attemptsCResult.Value!);
            var attemptC = attemptsCResult.Value![0];
            Assert.Equal(ExecutionOutcome.Passed, attemptC.Outcome);
        }

        private class DeterministicOrchestrator : IAgentOrchestrator
        {
            private readonly List<string> _executedTasks = new();
            private readonly List<string> _orderedExecutions = new();

            public async Task<OrchestrationResult> ExecuteTaskAsync(string taskId, CancellationToken cancellationToken)
            {
                // Simulate task execution with deterministic order
                if (taskId == "task-b")
                {
                    _orderedExecutions.Add("task-b");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else if (taskId == "task-c")
                {
                    _orderedExecutions.Add("task-c");
                    _executedTasks.Add(taskId);
                    return new OrchestrationResult(taskId, true, 0, null);
                }
                else
                {
                    return new OrchestrationResult(taskId, true, 0, null);
                }
            }

            public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task DisposeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public IReadOnlyList<string> ExecutedTaskIds => _executedTasks;
            public IReadOnlyList<string> OrderedExecutions => _orderedExecutions;
        }
