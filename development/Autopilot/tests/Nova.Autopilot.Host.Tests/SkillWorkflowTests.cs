using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nova.Autopilot.Host;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using ContractsTaskStatus = Nova.Platform.Contracts.TaskStatus;
using Nova.Platform.Diagnostics;
using Nova.Platform.Processes;
using Nova.Platform.Security;
using Moq;

namespace Nova.Autopilot.Host.Tests;

/// <summary>
/// Tests for <see cref="SkillWorkflow"/>. Uses the real SQLite storage, real
/// <see cref="TaskService"/> lifecycle and a real <see cref="InMemoryLogger"/>,
/// with mocks for policy evaluation and the process runner so the suite is
/// deterministic and fast.
/// </summary>
[TestClass]
public sealed class SkillWorkflowTests : IDisposable
{
    private const string SkillName = "dotnet";
    private const string Description = "Build the solution";
    private const string AllowedReason = "Allowed";

    private readonly string _dbPath;
    private readonly string _tempDir;
    private SqliteStorage _storage;
    private readonly InMemoryLogger _logger;
    private readonly Mock<IPolicyEngine> _policyEngine;
    private readonly Mock<ISafeProcessRunner> _processRunner;
    private SkillWorkflow _workflow;

    public SkillWorkflowTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
        _storage = new SqliteStorage(_dbPath);
        var migrateResult = _storage.MigrateAsync().GetAwaiter().GetResult();
        Assert.IsTrue(migrateResult.IsSuccess, migrateResult.Message);

        _logger = new InMemoryLogger(Severity.Debug);
        _policyEngine = new Mock<IPolicyEngine>(MockBehavior.Strict);
        _processRunner = new Mock<ISafeProcessRunner>(MockBehavior.Strict);

        var taskService = new TaskService(_storage, _logger);
        _workflow = new SkillWorkflow(_storage, taskService, _policyEngine.Object, _processRunner.Object, _logger);

        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
        try { File.Delete(_dbPath); } catch { /* best effort */ }
        try { Directory.Delete(_tempDir, true); } catch { /* best effort */ }
    }

    [TestMethod]
    public async Task ExecuteAsync_WithEmptySkillName_ReturnsInvalidArgument()
    {
        // Act
        var result = await _workflow.ExecuteAsync(
            skillName: "",
            description: Description,
            workspacePath: _tempDir);

        // Assert
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(ErrorCodes.InvalidArgument, result.ErrorCode);
        _policyEngine.VerifyNoOtherCalls();
        _processRunner.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task ExecuteAsync_WithEmptyDescription_ReturnsInvalidArgument()
    {
        // Act
        var result = await _workflow.ExecuteAsync(
            skillName: SkillName,
            description: "",
            workspacePath: _tempDir);

        // Assert
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(ErrorCodes.InvalidArgument, result.ErrorCode);
        _policyEngine.VerifyNoOtherCalls();
        _processRunner.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task ExecuteAsync_WithEmptyWorkspacePath_ReturnsInvalidArgument()
    {
        // Act
        var result = await _workflow.ExecuteAsync(
            skillName: SkillName,
            description: Description,
            workspacePath: "");

        // Assert
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(ErrorCodes.InvalidArgument, result.ErrorCode);
        _policyEngine.VerifyNoOtherCalls();
        _processRunner.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task ExecuteAsync_WithRelativeWorkspacePath_ReturnsInvalidArgument()
    {
        // Act
        var result = await _workflow.ExecuteAsync(
            skillName: SkillName,
            description: Description,
            workspacePath: "relative/workspace");

        // Assert
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(ErrorCodes.InvalidArgument, result.ErrorCode);
        _policyEngine.VerifyNoOtherCalls();
        _processRunner.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task ExecuteAsync_WithDeniedPolicy_ReturnsPolicyDenied()
    {
        // Arrange
        _policyEngine
            .Setup(p => p.Evaluate(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns(PolicyDecisionResult.Denied("Not allowed"));

        // Act
        var result = await _workflow.ExecuteAsync(SkillName, Description, _tempDir);

        // Assert
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(ErrorCodes.PolicyDenied, result.ErrorCode);
        _processRunner.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task ExecuteAsync_WithFailingProcess_ReturnsProcessExecutionFailedAndFailedTask()
    {
        // Arrange
        _policyEngine
            .Setup(p => p.Evaluate(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns(PolicyDecisionResult.Allowed(AllowedReason));

        _processRunner
            .Setup(r => r.RunAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<ProcessExecutionPolicy>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProcessResult(
                SkillName,
                new[] { "--skill", SkillName, "--description", Description, "--workspace", _tempDir },
                _tempDir,
                ExitCode: 1,
                StandardOutput: string.Empty,
                StandardError: "Build failed",
                Duration: TimeSpan.FromSeconds(1),
                StartedUtc: DateTimeOffset.UtcNow.AddSeconds(-1),
                ExitedUtc: DateTimeOffset.UtcNow,
                TimedOut: false,
                Cancelled: false,
                ErrorCode: ErrorCodes.ProcessExecutionFailed,
                ErrorMessage: "Build failed."));

        // Act
        var result = await _workflow.ExecuteAsync(SkillName, Description, _tempDir);
        Assert.IsFalse(result.IsSuccess, result.Message);
        Assert.AreEqual(ErrorCodes.ProcessExecutionFailed, result.ErrorCode);

        var tasksResult = await _storage.ListTasksAsync();
        Assert.IsTrue(tasksResult.IsSuccess, tasksResult.Message);
        Assert.AreNotEqual(0, tasksResult.Value!.Count);
        var task = tasksResult.Value![0];
        Assert.AreEqual(ContractsTaskStatus.Failed, task!.Status);

        var attemptsResult = await _storage.ListAttemptsAsync(task.TaskId);
        Assert.IsTrue(attemptsResult.IsSuccess);
        Assert.AreEqual(1, attemptsResult.Value!.Count);
        Assert.AreEqual(ExecutionOutcome.Failed, attemptsResult.Value![0].Outcome);
        Assert.AreEqual(1, attemptsResult.Value![0].ExitCode);
        Assert.AreEqual(ErrorCodes.ProcessExecutionFailed, attemptsResult.Value![0].ErrorCode);
    }

    [TestMethod]
    public async Task RecoverFromStorageAsync_RestoresUnfinishedTasksAndRespectsCompletedState()
    {
        // 1. Create a workflow with dependent tasks
        var workflowId = Guid.NewGuid().ToString("N");
        var task1 = new TaskRecord("task1", "corr1", ContractsTaskStatus.Queued, AgentRole.Implementer, "Task 1", "", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, workflowId);
        var task2 = new TaskRecord("task2", "corr2", ContractsTaskStatus.Queued, AgentRole.Implementer, "Task 2", "", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, workflowId);
        var task3 = new TaskRecord("task3", "corr3", ContractsTaskStatus.Queued, AgentRole.Implementer, "Task 3", "", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, workflowId);

        // Task2 depends on Task1, Task3 depends on Task2
        var createTask1 = await _storage.CreateTaskAsync(task1, CancellationToken.None);
        Assert.IsTrue(createTask1.IsSuccess, createTask1.Message);
        var createTask2 = await _storage.CreateTaskAsync(task2, CancellationToken.None);
        Assert.IsTrue(createTask2.IsSuccess, createTask2.Message);
        var createTask3 = await _storage.CreateTaskAsync(task3, CancellationToken.None);
        Assert.IsTrue(createTask3.IsSuccess, createTask3.Message);

        var dependencyResult1 = await _storage.AddDependencyAsync(workflowId, "task2", "task1", CancellationToken.None);
        Assert.IsTrue(dependencyResult1.IsSuccess, dependencyResult1.Message);
        var dependencyResult2 = await _storage.AddDependencyAsync(workflowId, "task3", "task2", CancellationToken.None);
        Assert.IsTrue(dependencyResult2.IsSuccess, dependencyResult2.Message);

        // 2. Execute task1 successfully
        _policyEngine.Setup(p => p.Evaluate(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns(PolicyDecisionResult.Allowed(AllowedReason));

        var processResult = new ProcessResult(
            SkillName,
            new[] { "--skill", SkillName, "--description", Description, "--workspace", _tempDir },
            _tempDir,
            ExitCode: 0,
            StandardOutput: "Task 1 completed",
            StandardError: string.Empty,
            Duration: TimeSpan.FromSeconds(1),
            StartedUtc: DateTimeOffset.UtcNow.AddSeconds(-1),
            ExitedUtc: DateTimeOffset.UtcNow,
            TimedOut: false,
            Cancelled: false,
            ErrorCode: null,
            ErrorMessage: null);

        _processRunner.Setup(r => r.RunAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(),
            It.IsAny<ProcessExecutionPolicy>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(processResult);

        // Mark task1 as completed
        var updateResult = await _storage.UpdateTaskStatusAsync(task1.TaskId, ContractsTaskStatus.Completed, CancellationToken.None);
        Assert.IsTrue(updateResult.IsSuccess, updateResult.Message);

        // 3. Persist an attempt record for task1
        var attemptResult = await _storage.CreateAttemptAsync(new ExecutionHistoryRecord(
            "attempt1", task1.TaskId, DateTimeOffset.UtcNow.AddSeconds(-1), DateTimeOffset.UtcNow,
            ExecutionOutcome.Passed, 0, null, "Task 1 completed"), CancellationToken.None);
        Assert.IsTrue(attemptResult.IsSuccess, attemptResult.Message);

        // 4. Dispose original storage (simulates process restart)
        _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();

        // 5. Create new storage instance using the same database file (data retained)
        _storage = new SqliteStorage(_dbPath);
        var migrateResult = _storage.MigrateAsync().GetAwaiter().GetResult();
        Assert.IsTrue(migrateResult.IsSuccess, migrateResult.Message);

        var newTaskService = new TaskService(_storage, _logger);
        _workflow = new SkillWorkflow(_storage, newTaskService, _policyEngine.Object, _processRunner.Object, _logger);

        // 6. Invoke recovery
        await _workflow.RecoverFromStorageAsync(CancellationToken.None);

        // 7. Verify unfinished tasks resume
        var allTasksResult = await _storage.ListTasksAsync();
        Assert.IsTrue(allTasksResult.IsSuccess, allTasksResult.Message);
        var tasks = allTasksResult.Value!.ToDictionary(t => t.TaskId);
        Assert.AreEqual(3, tasks.Count);
        Assert.AreEqual(ContractsTaskStatus.Completed, tasks["task1"].Status); // task1 unchanged
        Assert.AreEqual(ContractsTaskStatus.Queued, tasks["task2"].Status);   // task2
        Assert.AreEqual(ContractsTaskStatus.Queued, tasks["task3"].Status);   // task3

        // 8. Verify completed tasks are not executed again
        var attemptsResult = await _storage.ListAttemptsAsync(task1.TaskId);
        Assert.IsTrue(attemptsResult.IsSuccess);
        Assert.AreEqual(1, attemptsResult.Value!.Count);
        Assert.AreEqual(ExecutionOutcome.Passed, attemptsResult.Value![0].Outcome);

        // 9. Verify dependencies are respected
        var dependencyResult = await _storage.ListDependenciesAsync(new[] { "task2", "task3" }, workflowId, CancellationToken.None);
        Assert.IsTrue(dependencyResult.IsSuccess, dependencyResult.Message);
        var dependencies = dependencyResult.Value!;
        Assert.AreEqual(2, dependencies.Count);
        Assert.IsTrue(dependencies.ContainsKey("task2") && dependencies["task2"]!.Contains("task1"));
        Assert.IsTrue(dependencies.ContainsKey("task3") && dependencies["task3"]!.Contains("task2"));

        // 10. Invoke recovery a second time and verify no duplicate execution
        await _workflow.RecoverFromStorageAsync(CancellationToken.None);

        // Verify no new attempts were created
        var attemptsResult2 = await _storage.ListAttemptsAsync(task2.TaskId);
        Assert.IsTrue(attemptsResult2.IsSuccess);
        Assert.AreEqual(0, attemptsResult2.Value!.Count); // no new attempts for task2

        var attemptsResult3 = await _storage.ListAttemptsAsync(task3.TaskId);
        Assert.IsTrue(attemptsResult3.IsSuccess);
        Assert.AreEqual(0, attemptsResult3.Value!.Count); // no new attempts for task3
    }

    [TestMethod]
    public async Task ExecuteAsync_WithSuccess_CompletesTaskAndPersistsAttemptAndBundle()
    {
        // Arrange
        _policyEngine
            .Setup(p => p.Evaluate(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns(PolicyDecisionResult.Allowed(AllowedReason));

        var started = DateTimeOffset.UtcNow.AddSeconds(-1);
        var exited = DateTimeOffset.UtcNow;

        _processRunner
            .Setup(r => r.RunAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<ProcessExecutionPolicy>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProcessResult(
                SkillName,
                new[] { "--skill", SkillName, "--description", Description, "--workspace", _tempDir },
                _tempDir,
                ExitCode: 0,
                StandardOutput: "All tests passed",
                StandardError: string.Empty,
                Duration: exited - started,
                StartedUtc: started,
                ExitedUtc: exited,
                TimedOut: false,
                Cancelled: false,
                ErrorCode: null,
                ErrorMessage: null));

        // Act
        var result = await _workflow.ExecuteAsync(SkillName, Description, _tempDir);

        // Assert
        Assert.IsTrue(result.IsSuccess, result.Message);

        var tasksResult = await _storage.ListTasksAsync();
        Assert.IsTrue(tasksResult.IsSuccess, tasksResult.Message);
        Assert.AreNotEqual(0, tasksResult.Value!.Count);
        var task = tasksResult.Value![0];
        Assert.AreEqual(ContractsTaskStatus.Completed, task!.Status);

        var attemptsResult = await _storage.ListAttemptsAsync(task.TaskId);
        Assert.IsTrue(attemptsResult.IsSuccess);
        Assert.AreEqual(1, attemptsResult.Value!.Count);
        Assert.AreEqual(ExecutionOutcome.Passed, attemptsResult.Value![0].Outcome);
        Assert.AreEqual(0, attemptsResult.Value![0].ExitCode);
        Assert.IsNull(attemptsResult.Value![0].ErrorCode);
        Assert.AreEqual("All tests passed", attemptsResult.Value![0].Message);

        var bundlesResult = await _storage.ListBundlesAsync(task.TaskId);
        Assert.IsTrue(bundlesResult.IsSuccess);
        Assert.AreEqual(1, bundlesResult.Value!.Count);
        Assert.AreEqual(1, bundlesResult.Value![0].FileCount);
        Assert.AreEqual("All tests passed".Length, bundlesResult.Value![0].TotalBytes);
    }

    [TestMethod]
    public async Task ExecuteAsync_PropagatesCancellationTokenToProcessRunner()
    {
        // Arrange
        _policyEngine
            .Setup(p => p.Evaluate(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns(PolicyDecisionResult.Allowed(AllowedReason));

        using var cts = new CancellationTokenSource();

        // The workflow checks the token before invoking the runner, so the
        // cancellation must land while the run is in flight: the mock cancels
        // the token as soon as it is entered and reports a cancelled process.
        var processResult = new ProcessResult(
            SkillName,
            Array.Empty<string>(),
            _tempDir,
            ExitCode: 0,
            StandardOutput: string.Empty,
            StandardError: string.Empty,
            Duration: TimeSpan.Zero,
            StartedUtc: DateTimeOffset.UtcNow,
            ExitedUtc: DateTimeOffset.UtcNow,
            TimedOut: false,
            Cancelled: true,
            ErrorCode: ErrorCodes.ProcessCancelled,
            ErrorMessage: "Process was cancelled.");

        _processRunner
            .Setup(r => r.RunAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<ProcessExecutionPolicy>(), cts.Token))
            .Returns(() =>
            {
                cts.Cancel();
                return Task.FromResult(processResult);
            });

        var result = await _workflow.ExecuteAsync(SkillName, Description, _tempDir, cts.Token);

        // Assert
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(ErrorCodes.ProcessCancelled, result.ErrorCode);

        _processRunner.Verify(
            r => r.RunAsync(SkillName, It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<ProcessExecutionPolicy>(), cts.Token),
            Times.Once);
    }
}
