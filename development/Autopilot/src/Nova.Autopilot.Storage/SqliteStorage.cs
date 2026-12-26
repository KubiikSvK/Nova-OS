namespace Nova.Autopilot.Storage;

/// <summary>
/// SQLite-backed implementation of <see cref="IStorage"/>. Persists tasks,
/// execution history, and evidence bundles in a local SQLite database.
/// </summary>
public sealed class SqliteStorage : IStorage
{
    private readonly string _connectionString;
    private readonly MigrationRunner _migrations;

    /// <inheritdoc/>
    public string DatabasePath { get; }

    /// <summary>Creates a SQLite storage instance at the given database path.</summary>
    public SqliteStorage(string databasePath)
    {
        DatabasePath = databasePath;
        _connectionString = $"Data Source={databasePath}";
        _migrations = new MigrationRunner(_connectionString);
    }

    /// <inheritdoc/>
    public async Task<Result> MigrateAsync(CancellationToken cancellationToken = default)
        => await _migrations.MigrateAsync(cancellationToken);

    /// <inheritdoc/>
    public async Task<bool> IsMigratedAsync(CancellationToken cancellationToken = default)
        => await _migrations.IsMigratedAsync(cancellationToken);

    /// <inheritdoc/>
    public async Task<Result> CreateTaskAsync(TaskRecord record, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO tasks (task_id, correlation_id, status, role, description,
                    workspace_path, target_branch, created_utc, updated_utc, workflow_id)
                VALUES (@taskId, @correlationId, @status, @role, @description,
                    @workspacePath, @targetBranch, @createdUtc, @updatedUtc, @workflowId)";
            cmd.Parameters.AddWithValue("@taskId", record.TaskId);
            cmd.Parameters.AddWithValue("@correlationId", record.CorrelationId);
            cmd.Parameters.AddWithValue("@status", record.Status.ToString());
            cmd.Parameters.AddWithValue("@role", record.Role.ToString());
            cmd.Parameters.AddWithValue("@description", record.Description);
            cmd.Parameters.AddWithValue("@workspacePath", record.WorkspacePath);
            cmd.Parameters.AddWithValue("@targetBranch", (object?)record.TargetBranch ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@createdUtc", record.CreatedUtc.ToString("O"));
            cmd.Parameters.AddWithValue("@updatedUtc", record.UpdatedUtc.ToString("O"));
            cmd.Parameters.AddWithValue("@workflowId", record.WorkflowId ?? string.Empty);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to create task: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result<TaskRecord>> GetTaskAsync(string taskId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT task_id, correlation_id, status, role, description,
                       workspace_path, target_branch, created_utc, updated_utc, workflow_id
                FROM tasks WHERE task_id = @taskId";
            cmd.Parameters.AddWithValue("@taskId", taskId);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                return Result<TaskRecord>.Failure(ErrorCodes.NotFound, $"Task not found: {taskId}");

            return Result<TaskRecord>.Success(new TaskRecord(
                reader.GetString(0),
                reader.GetString(1),
                Enum.Parse<TaskStatus>(reader.GetString(2)),
                Enum.Parse<AgentRole>(reader.GetString(3)),
                reader.GetString(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                DateTimeOffset.Parse(reader.GetString(7), null, System.Globalization.DateTimeStyles.RoundtripKind),
                DateTimeOffset.Parse(reader.GetString(8), null, System.Globalization.DateTimeStyles.RoundtripKind),
                reader.IsDBNull(9) ? string.Empty : reader.GetString(9)));
        }
        catch (Exception ex)
        {
            return Result<TaskRecord>.Failure(ErrorCodes.StorageFailed, $"Failed to get task: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result> UpdateTaskStatusAsync(string taskId, TaskStatus status, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE tasks SET status = @status, updated_utc = @updatedUtc
                WHERE task_id = @taskId";
            cmd.Parameters.AddWithValue("@status", status.ToString());
            cmd.Parameters.AddWithValue("@updatedUtc", DateTimeOffset.UtcNow.ToString("O"));
            cmd.Parameters.AddWithValue("@taskId", taskId);

            var rows = await cmd.ExecuteNonQueryAsync(cancellationToken);
            return rows > 0
                ? Result.Success()
                : Result.Failure(ErrorCodes.NotFound, $"Task not found: {taskId}");
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to update task status: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result<IReadOnlyList<TaskRecord>>> ListTasksAsync(TaskStatus? status = null, CancellationToken cancellationToken = default)
    {
        var results = new List<TaskRecord>();
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            var sql = status is null
                ? "SELECT task_id, correlation_id, status, role, description, workspace_path, target_branch, created_utc, updated_utc, workflow_id FROM tasks ORDER BY created_utc DESC"
                : "SELECT task_id, correlation_id, status, role, description, workspace_path, target_branch, created_utc, updated_utc, workflow_id FROM tasks WHERE status = @status ORDER BY created_utc DESC";

            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            if (status is not null)
                cmd.Parameters.AddWithValue("@status", status.ToString());

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new TaskRecord(
                    reader.GetString(0),
                    reader.GetString(1),
                    Enum.Parse<TaskStatus>(reader.GetString(2)),
                    Enum.Parse<AgentRole>(reader.GetString(3)),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6),
                    DateTimeOffset.Parse(reader.GetString(7), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    DateTimeOffset.Parse(reader.GetString(8), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    reader.IsDBNull(9) ? string.Empty : reader.GetString(9)));
            }
        }
        catch (Exception ex)
        {
            return Result<IReadOnlyList<TaskRecord>>.Failure(ErrorCodes.StorageFailed, $"Failed to list tasks: {ex.Message}");
        }
        return Result<IReadOnlyList<TaskRecord>>.Success(results);
    }

    /// <inheritdoc/>
    public async Task<Result> CreateAttemptAsync(ExecutionHistoryRecord record, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO execution_history (attempt_id, task_id, started_utc, completed_utc,
                    outcome, exit_code, error_code, message)
                VALUES (@attemptId, @taskId, @startedUtc, @completedUtc,
                    @outcome, @exitCode, @errorCode, @message)";
            cmd.Parameters.AddWithValue("@attemptId", record.AttemptId);
            cmd.Parameters.AddWithValue("@taskId", record.TaskId);
            cmd.Parameters.AddWithValue("@startedUtc", record.StartedUtc.ToString("O"));
            cmd.Parameters.AddWithValue("@completedUtc", (object?)record.CompletedUtc?.ToString("O") ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@outcome", record.Outcome.ToString());
            cmd.Parameters.AddWithValue("@exitCode", (object?)record.ExitCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@errorCode", (object?)record.ErrorCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@message", (object?)record.Message ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to create attempt: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result> UpdateAttemptAsync(string attemptId, ExecutionOutcome outcome, int? exitCode = null,
        string? errorCode = null, string? message = null, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE execution_history
                SET outcome = @outcome, completed_utc = @completedUtc, exit_code = @exitCode,
                    error_code = @errorCode, message = @message
                WHERE attempt_id = @attemptId";
            cmd.Parameters.AddWithValue("@outcome", outcome.ToString());
            cmd.Parameters.AddWithValue("@completedUtc", DateTimeOffset.UtcNow.ToString("O"));
            cmd.Parameters.AddWithValue("@exitCode", (object?)exitCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@errorCode", (object?)errorCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@message", (object?)message ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@attemptId", attemptId);

            var rows = await cmd.ExecuteNonQueryAsync(cancellationToken);
            return rows > 0
                ? Result.Success()
                : Result.Failure(ErrorCodes.NotFound, $"Attempt not found: {attemptId}");
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to update attempt: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result<IReadOnlyList<ExecutionHistoryRecord>>> ListAttemptsAsync(string taskId, CancellationToken cancellationToken = default)
    {
        var results = new List<ExecutionHistoryRecord>();
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT attempt_id, task_id, started_utc, completed_utc, outcome,
                       exit_code, error_code, message
                FROM execution_history WHERE task_id = @taskId ORDER BY started_utc ASC";
            cmd.Parameters.AddWithValue("@taskId", taskId);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new ExecutionHistoryRecord(
                    reader.GetString(0),
                    reader.GetString(1),
                    DateTimeOffset.Parse(reader.GetString(2), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    reader.IsDBNull(3) ? null : DateTimeOffset.Parse(reader.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    Enum.Parse<ExecutionOutcome>(reader.GetString(4)),
                    reader.IsDBNull(5) ? null : reader.GetInt32(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6),
                    reader.IsDBNull(7) ? null : reader.GetString(7)));
            }
        }
        catch (Exception ex)
        {
            return Result<IReadOnlyList<ExecutionHistoryRecord>>.Failure(ErrorCodes.StorageFailed, $"Failed to list attempts: {ex.Message}");
        }
        return Result<IReadOnlyList<ExecutionHistoryRecord>>.Success(results);
    }

    /// <inheritdoc/>
    public async Task<Result> CreateBundleAsync(EvidenceBundle bundle, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO evidence_bundles (bundle_id, task_id, attempt_id, created_utc, file_count, total_bytes)
                VALUES (@bundleId, @taskId, @attemptId, @createdUtc, @fileCount, @totalBytes)";
            cmd.Parameters.AddWithValue("@bundleId", bundle.BundleId);
            cmd.Parameters.AddWithValue("@taskId", bundle.TaskId);
            cmd.Parameters.AddWithValue("@attemptId", bundle.AttemptId);
            cmd.Parameters.AddWithValue("@createdUtc", bundle.CreatedUtc.ToString("O"));
            cmd.Parameters.AddWithValue("@fileCount", bundle.FileCount);
            cmd.Parameters.AddWithValue("@totalBytes", bundle.TotalBytes);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to create evidence bundle: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result<IReadOnlyList<EvidenceBundle>>> ListBundlesAsync(string taskId, CancellationToken cancellationToken = default)
    {
        var results = new List<EvidenceBundle>();
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT bundle_id, task_id, attempt_id, created_utc, file_count, total_bytes
                FROM evidence_bundles WHERE task_id = @taskId ORDER BY created_utc ASC";
            cmd.Parameters.AddWithValue("@taskId", taskId);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new EvidenceBundle(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    DateTimeOffset.Parse(reader.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    reader.GetInt32(4),
                    reader.GetInt64(5)));
            }
        }
        catch (Exception ex)
        {
            return Result<IReadOnlyList<EvidenceBundle>>.Failure(ErrorCodes.StorageFailed, $"Failed to list bundles: {ex.Message}");
        }
        return Result<IReadOnlyList<EvidenceBundle>>.Success(results);
    }

    /// <inheritdoc/>
    public async Task<Result> CreateAsync(SkillRegistryRecord record, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO skill_registry (skill_id, name, description, version,
                    compatibility, safety, maintainability, keywords, approved,
                    created_utc, updated_utc)
                VALUES (@skillId, @name, @description, @version, @compatibility,
                    @safety, @maintainability, @keywords, @approved,
                    @createdUtc, @updatedUtc)";
            cmd.Parameters.AddWithValue("@skillId", record.SkillId);
            cmd.Parameters.AddWithValue("@name", record.Name);
            cmd.Parameters.AddWithValue("@description", record.Description);
            cmd.Parameters.AddWithValue("@version", record.Version);
            cmd.Parameters.AddWithValue("@compatibility", record.Compatibility);
            cmd.Parameters.AddWithValue("@safety", record.Safety);
            cmd.Parameters.AddWithValue("@maintainability", record.Maintainability);
            cmd.Parameters.AddWithValue("@keywords", record.Keywords);
            cmd.Parameters.AddWithValue("@approved", record.Approved ? 1 : 0);
            cmd.Parameters.AddWithValue("@createdUtc", record.CreatedUtc.ToString("O"));
            cmd.Parameters.AddWithValue("@updatedUtc", record.UpdatedUtc.ToString("O"));

            await cmd.ExecuteNonQueryAsync(cancellationToken);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to create skill record: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result<IReadOnlyList<SkillRegistryRecord>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<SkillRegistryRecord>();
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT skill_id, name, description, version, compatibility, safety,
                       maintainability, keywords, approved, created_utc, updated_utc
                FROM skill_registry ORDER BY name ASC";
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new SkillRegistryRecord(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.GetString(7),
                    reader.GetInt64(8) != 0,
                    DateTimeOffset.Parse(reader.GetString(9), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    DateTimeOffset.Parse(reader.GetString(10), null, System.Globalization.DateTimeStyles.RoundtripKind)));
            }
        }
        catch (Exception ex)
        {
            return Result<IReadOnlyList<SkillRegistryRecord>>.Failure(ErrorCodes.StorageFailed, $"Failed to list skill registry: {ex.Message}");
        }
        return Result<IReadOnlyList<SkillRegistryRecord>>.Success(results);
    }

    /// <inheritdoc/>
    public async Task<Result> UpdateAsync(SkillRegistryRecord record, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE skill_registry
                SET name = @name, description = @description, version = @version,
                    compatibility = @compatibility, safety = @safety,
                    maintainability = @maintainability, keywords = @keywords,
                    approved = @approved, updated_utc = @updatedUtc
                WHERE skill_id = @skillId";
            cmd.Parameters.AddWithValue("@skillId", record.SkillId);
            cmd.Parameters.AddWithValue("@name", record.Name);
            cmd.Parameters.AddWithValue("@description", record.Description);
            cmd.Parameters.AddWithValue("@version", record.Version);
            cmd.Parameters.AddWithValue("@compatibility", record.Compatibility);
            cmd.Parameters.AddWithValue("@safety", record.Safety);
            cmd.Parameters.AddWithValue("@maintainability", record.Maintainability);
            cmd.Parameters.AddWithValue("@keywords", record.Keywords);
            cmd.Parameters.AddWithValue("@approved", record.Approved ? 1 : 0);
            cmd.Parameters.AddWithValue("@updatedUtc", record.UpdatedUtc.ToString("O"));

            var rows = await cmd.ExecuteNonQueryAsync(cancellationToken);
            return rows > 0
                ? Result.Success()
                : Result.Failure(ErrorCodes.NotFound, $"Skill record not found: {record.SkillId}");
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to update skill record: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result> DeleteAsync(string skillId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM skill_registry WHERE skill_id = @skillId";
            cmd.Parameters.AddWithValue("@skillId", skillId);

            var rows = await cmd.ExecuteNonQueryAsync(cancellationToken);
            return rows > 0
                ? Result.Success()
                : Result.Failure(ErrorCodes.NotFound, $"Skill record not found: {skillId}");
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to delete skill record: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result> AddDependencyAsync(string workflowId, string taskId, string dependsOnTaskId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT OR IGNORE INTO task_dependencies (workflow_id, task_id, depends_on_task_id, created_utc)
                VALUES (@workflowId, @taskId, @dependsOnTaskId, @createdUtc)";
            cmd.Parameters.AddWithValue("@workflowId", workflowId ?? string.Empty);
            cmd.Parameters.AddWithValue("@taskId", taskId);
            cmd.Parameters.AddWithValue("@dependsOnTaskId", dependsOnTaskId);
            cmd.Parameters.AddWithValue("@createdUtc", DateTimeOffset.UtcNow.ToString("O"));

            await cmd.ExecuteNonQueryAsync(cancellationToken);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to add task dependency: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result<IReadOnlyDictionary<string, IReadOnlyList<string>>>> ListDependenciesAsync(IEnumerable<string> taskIds, string workflowId, CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, List<string>>();
        var ids = taskIds.ToList();
        if (ids.Count == 0)
            return Result<IReadOnlyDictionary<string, IReadOnlyList<string>>>.Success(new Dictionary<string, IReadOnlyList<string>>());

        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            var inClause = string.Join(",", ids.Select((_, i) => $"@id{i}"));
            using var cmd = connection.CreateCommand();
            cmd.CommandText = $"SELECT task_id, depends_on_task_id FROM task_dependencies WHERE task_id IN ({inClause}) AND workflow_id = @workflowId";

            for (int i = 0; i < ids.Count; i++)
            {
                cmd.Parameters.AddWithValue($"@id{i}", ids[i]);
            }
            cmd.Parameters.AddWithValue("@workflowId", workflowId ?? string.Empty);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var taskId = reader.GetString(0);
                var dependsOn = reader.GetString(1);

                if (!result.TryGetValue(taskId, out var list))
                {
                    list = new List<string>();
                    result[taskId] = list;
                }
                list.Add(dependsOn);
            }

            return Result<IReadOnlyDictionary<string, IReadOnlyList<string>>>.Success(result.ToDictionary(k => k.Key, k => (IReadOnlyList<string>)k.Value));
        }
        catch (Exception ex)
        {
            return Result<IReadOnlyDictionary<string, IReadOnlyList<string>>>.Failure(ErrorCodes.StorageFailed, $"Failed to list dependencies: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result> CreateRecoveryRecordAsync(RecoveryRecord record, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO recovery_records (recovery_id, task_id, detected_utc, reason, resolution, details)
                VALUES (@recoveryId, @taskId, @detectedUtc, @reason, @resolution, @details)";
            cmd.Parameters.AddWithValue("@recoveryId", record.RecoveryId);
            cmd.Parameters.AddWithValue("@taskId", record.TaskId);
            cmd.Parameters.AddWithValue("@detectedUtc", record.DetectedUtc.ToString("O"));
            cmd.Parameters.AddWithValue("@reason", record.Reason);
            cmd.Parameters.AddWithValue("@resolution", record.Resolution);
            cmd.Parameters.AddWithValue("@details", (object?)record.Details ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync(cancellationToken);
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.StorageFailed, $"Failed to create recovery record: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<Result<IReadOnlyList<RecoveryRecord>>> GetRecoveryRecordsAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<RecoveryRecord>();
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT recovery_id, task_id, detected_utc, reason, resolution, details
                FROM recovery_records ORDER BY detected_utc ASC";
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new RecoveryRecord(
                    reader.GetString(0),
                    reader.GetString(1),
                    DateTimeOffset.Parse(reader.GetString(2), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5)));
            }
        }
        catch (Exception ex)
        {
            return Result<IReadOnlyList<RecoveryRecord>>.Failure(ErrorCodes.StorageFailed, $"Failed to list recovery records: {ex.Message}");
        }
        return Result<IReadOnlyList<RecoveryRecord>>.Success(results);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        // SqliteStorage holds no long-lived connection; nothing to dispose.
        await Task.CompletedTask;
    }
}
