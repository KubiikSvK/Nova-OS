using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nova.Autopilot.Host;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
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
    private readonly SqliteStorage _storage;
    private readonly InMemoryLogger _logger;
    private readonly Mock<IPolicyEngine> _policyEngine;
    private readonly Mock<ISafeProcessRunner> _processRunner;
    private readonly SkillWorkflow _workflow;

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

        // Assert
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(ErrorCodes.ProcessExecutionFailed, result.ErrorCode);
        Assert.AreEqual("Build failed.", result.Message);

        var tasks = await _storage.ListTasksAsync();
        Assert.AreNotEqual(0, tasks.Count);
        var task = tasks[0];
        Assert.AreEqual(Platform.Contracts.TaskStatus.Failed, task!.Status);

        var attempts = await _storage.ListAttemptsAsync(task.TaskId);
        Assert.AreEqual(1, attempts.Count);
        Assert.AreEqual(ExecutionOutcome.Failed, attempts[0].Outcome);
        Assert.AreEqual(1, attempts[0].ExitCode);
        Assert.AreEqual(ErrorCodes.ProcessExecutionFailed, attempts[0].ErrorCode);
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

        var tasks = await _storage.ListTasksAsync();
        Assert.AreNotEqual(0, tasks.Count);
        var task = tasks[0];
        Assert.AreEqual(Platform.Contracts.TaskStatus.Completed, task!.Status);

        var attempts = await _storage.ListAttemptsAsync(task.TaskId);
        Assert.AreEqual(1, attempts.Count);
        Assert.AreEqual(ExecutionOutcome.Passed, attempts[0].Outcome);
        Assert.AreEqual(0, attempts[0].ExitCode);
        Assert.IsNull(attempts[0].ErrorCode);
        Assert.AreEqual("All tests passed", attempts[0].Message);

        var bundles = await _storage.ListBundlesAsync(task.TaskId);
        Assert.AreEqual(1, bundles.Count);
        Assert.AreEqual(1, bundles[0].FileCount);
        Assert.AreEqual("All tests passed".Length, bundles[0].TotalBytes);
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
