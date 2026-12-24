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
    }

    public void Dispose()
    {
        _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
        try { File.Delete(_dbPath); } catch { }
    }

    [Fact]
    public async Task MigrateAsync_CreatesTables()
    {
        var result = await _storage.MigrateAsync();
        Assert.True(result.IsSuccess, result.Message);

        Assert.True(await _storage.IsMigratedAsync());
    }

    [Fact]
    public async Task CreateAndGetTask_RoundTrip()
    {
        await _storage.MigrateAsync();

        var record = new TaskRecord(
            "task-1", "corr-1", TaskStatus.Draft, AgentRole.Implementer,
            "Test task", @"C:\workspace\task-1", null,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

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
    }

    [Fact]
    public async Task GetTask_Missing_ReturnsNotFound()
    {
        await _storage.MigrateAsync();

        var result = await _storage.GetTaskAsync("does-not-exist");
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateTaskStatus_ChangesStatus()
    {
        await _storage.MigrateAsync();

        var record = new TaskRecord(
            "task-2", "corr-2", TaskStatus.Draft, AgentRole.Implementer,
            "Status task", @"C:\workspace\task-2", null,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        await _storage.CreateTaskAsync(record);

        var updateResult = await _storage.UpdateTaskStatusAsync("task-2", TaskStatus.Implementing);
        Assert.True(updateResult.IsSuccess, updateResult.Message);

        var getResult = await _storage.GetTaskAsync("task-2");
        Assert.True(getResult.IsSuccess);
        Assert.Equal(TaskStatus.Implementing, getResult.Value.Status);
    }

    [Fact]
    public async Task UpdateTaskStatus_Missing_ReturnsNotFound()
    {
        await _storage.MigrateAsync();

        var result = await _storage.UpdateTaskStatusAsync("missing", TaskStatus.Completed);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task ListTasks_FiltersByStatus()
    {
        await _storage.MigrateAsync();

        await _storage.CreateTaskAsync(new TaskRecord("t-a", "c-a", TaskStatus.Draft, AgentRole.Implementer, "A", @"C:\w\a", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
        await _storage.CreateTaskAsync(new TaskRecord("t-b", "c-b", TaskStatus.Ready, AgentRole.Implementer, "B", @"C:\w\b", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
        await _storage.CreateTaskAsync(new TaskRecord("t-c", "c-c", TaskStatus.Draft, AgentRole.Reviewer, "C", @"C:\w\c", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));

        var drafts = await _storage.ListTasksAsync(TaskStatus.Draft);
        Assert.Equal(2, drafts.Count);

        var ready = await _storage.ListTasksAsync(TaskStatus.Ready);
        Assert.Single(ready);

        var all = await _storage.ListTasksAsync();
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task CreateAndGetAttempt_RoundTrip()
    {
        await _storage.MigrateAsync();

        await _storage.CreateTaskAsync(new TaskRecord("task-att", "c-att", TaskStatus.Draft, AgentRole.Implementer, "Attempt task", @"C:\w\att", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));

        var started = DateTimeOffset.UtcNow;
        var attempt = new ExecutionHistoryRecord("attempt-1", "task-att", started, null, ExecutionOutcome.NotRun, null, null, null);
        var createResult = await _storage.CreateAttemptAsync(attempt);
        Assert.True(createResult.IsSuccess, createResult.Message);

        var attempts = await _storage.ListAttemptsAsync("task-att");
        Assert.Single(attempts);
        Assert.Equal("attempt-1", attempts[0].AttemptId);
        Assert.Equal(ExecutionOutcome.NotRun, attempts[0].Outcome);
    }

    [Fact]
    public async Task UpdateAttempt_ChangesOutcome()
    {
        await _storage.MigrateAsync();

        await _storage.CreateTaskAsync(new TaskRecord("task-att2", "c-att2", TaskStatus.Draft, AgentRole.Implementer, "Attempt2 task", @"C:\w\att2", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
        await _storage.CreateAttemptAsync(new ExecutionHistoryRecord("attempt-2", "task-att2", DateTimeOffset.UtcNow, null, ExecutionOutcome.NotRun, null, null, null));

        var updateResult = await _storage.UpdateAttemptAsync("attempt-2", ExecutionOutcome.Passed, 0, null, "All good");
        Assert.True(updateResult.IsSuccess, updateResult.Message);

        var attempts = await _storage.ListAttemptsAsync("task-att2");
        Assert.Single(attempts);
        Assert.Equal(ExecutionOutcome.Passed, attempts[0].Outcome);
        Assert.Equal(0, attempts[0].ExitCode);
        Assert.Equal("All good", attempts[0].Message);
    }

    [Fact]
    public async Task UpdateAttempt_Missing_ReturnsNotFound()
    {
        await _storage.MigrateAsync();

        var result = await _storage.UpdateAttemptAsync("missing-attempt", ExecutionOutcome.Failed);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAndListEvidenceBundle_RoundTrip()
    {
        await _storage.MigrateAsync();

        await _storage.CreateTaskAsync(new TaskRecord("task-ev", "c-ev", TaskStatus.Draft, AgentRole.Implementer, "Ev task", @"C:\w\ev", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
        await _storage.CreateAttemptAsync(new ExecutionHistoryRecord("attempt-ev", "task-ev", DateTimeOffset.UtcNow, null, ExecutionOutcome.NotRun, null, null, null));

        var bundle = new EvidenceBundle("bundle-1", "task-ev", "attempt-ev", DateTimeOffset.UtcNow, 3, 1024);
        var createResult = await _storage.CreateBundleAsync(bundle);
        Assert.True(createResult.IsSuccess, createResult.Message);

        var bundles = await _storage.ListBundlesAsync("task-ev");
        Assert.Single(bundles);
        Assert.Equal("bundle-1", bundles[0].BundleId);
        Assert.Equal(3, bundles[0].FileCount);
        Assert.Equal(1024, bundles[0].TotalBytes);
    }

    [Fact]
    public async Task Storage_WithInvalidPath_ReturnsMigrationFailed()
    {
        var badStorage = new SqliteStorage(@"C:\Nonexistent\Deeply\Nested\Path\That\Does\Not\Exist\test.db");
        var result = await badStorage.MigrateAsync();
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.MigrationFailed, result.ErrorCode);
        await badStorage.DisposeAsync();
    }

    [Fact]
    public async Task IsMigratedAsync_BeforeMigration_ReturnsFalse()
    {
        // No migration run yet.
        Assert.False(await _storage.IsMigratedAsync());
    }
}
