namespace Nova.Autopilot.Storage;

/// <summary>
/// Interface for persisting and querying task records.
/// </summary>
public interface ITaskStore
{
    /// <summary>Creates a new task record.</summary>
    Task<Result> CreateTaskAsync(TaskRecord record, CancellationToken cancellationToken = default);

    /// <summary>Retrieves a task by its ID.</summary>
    Task<Result<TaskRecord>> GetTaskAsync(string taskId, CancellationToken cancellationToken = default);

    /// <summary>Updates a task record's status.</summary>
    Task<Result> UpdateTaskStatusAsync(string taskId, TaskStatus status, CancellationToken cancellationToken = default);

    /// <summary>Lists tasks, optionally filtered by status.</summary>
    Task<Result<IReadOnlyList<TaskRecord>>> ListTasksAsync(TaskStatus? status = null, CancellationToken cancellationToken = default);

    /// <summary>Adds a dependency between two tasks.</summary>
    Task<Result> AddDependencyAsync(string workflowId, string taskId, string dependsOnTaskId, CancellationToken cancellationToken = default);

    /// <summary>Lists all dependencies for a set of tasks within a workflow.</summary>
    /// <returns>A result wrapping a dictionary mapping task IDs to their dependencies.</returns>
    Task<Result<IReadOnlyDictionary<string, IReadOnlyList<string>>>> ListDependenciesAsync(IEnumerable<string> taskIds, string workflowId, CancellationToken cancellationToken = default);

    /// <summary>Persists a recovery record for an interrupted task.</summary>
    Task<Result> CreateRecoveryRecordAsync(RecoveryRecord record, CancellationToken cancellationToken = default);

    /// <summary>Lists recovery records for interrupted tasks.</summary>
    Task<Result<IReadOnlyList<RecoveryRecord>>> GetRecoveryRecordsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Interface for persisting and querying skill registry records.
/// </summary>
public interface ISkillRegistryStore
{
    /// <summary>Creates a new skill registry record.</summary>
    Task<Result> CreateAsync(SkillRegistryRecord record, CancellationToken cancellationToken = default);

    /// <summary>Lists all skill registry records.</summary>
    Task<Result<IReadOnlyList<SkillRegistryRecord>>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Updates an existing skill registry record.</summary>
    Task<Result> UpdateAsync(SkillRegistryRecord record, CancellationToken cancellationToken = default);

    /// <summary>Deletes a skill registry record by its skill ID.</summary>
    Task<Result> DeleteAsync(string skillId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Interface for persisting and querying execution history.
/// </summary>
public interface IExecutionHistoryStore
{
    /// <summary>Creates a new execution history record.</summary>
    Task<Result> CreateAttemptAsync(ExecutionHistoryRecord record, CancellationToken cancellationToken = default);

    /// <summary>Updates an attempt's outcome.</summary>
    Task<Result> UpdateAttemptAsync(string attemptId, ExecutionOutcome outcome, int? exitCode = null,
        string? errorCode = null, string? message = null, CancellationToken cancellationToken = default);

    /// <summary>Lists attempts for a task.</summary>
    Task<Result<IReadOnlyList<ExecutionHistoryRecord>>> ListAttemptsAsync(string taskId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Interface for managing evidence bundles.
/// </summary>
public interface IEvidenceStore
{
    /// <summary>Creates a new evidence bundle record.</summary>
    Task<Result> CreateBundleAsync(EvidenceBundle bundle, CancellationToken cancellationToken = default);

    /// <summary>Lists bundles for a task.</summary>
    Task<Result<IReadOnlyList<EvidenceBundle>>> ListBundlesAsync(string taskId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Runs SQLite schema migrations against a database connection.
/// </summary>
public interface IMigrationRunner
{
    /// <summary>Applies all pending migrations to the database.</summary>
    Task<Result> MigrateAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns whether the database schema is at the latest version.</summary>
    Task<bool> IsMigratedAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Top-level storage facade combining task, execution, evidence, and migration
/// concerns behind a single disposables connection.
/// </summary>
public interface IStorage : ITaskStore, IExecutionHistoryStore, IEvidenceStore, IMigrationRunner, ISkillRegistryStore, IAsyncDisposable
{
    /// <summary>The path to the SQLite database file.</summary>
    string DatabasePath { get; }
}
