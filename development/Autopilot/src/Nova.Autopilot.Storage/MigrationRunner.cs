namespace Nova.Autopilot.Storage;

/// <summary>
/// Applies SQLite schema migrations. Migrations are numbered sequentially and
/// are applied exactly once, tracked in the <c>schema_migrations</c> table.
/// </summary>
public sealed class MigrationRunner : IMigrationRunner
{
    private readonly string _connectionString;

    /// <summary>The latest migration version.</summary>
    public const int LatestVersion = 4;

    /// <summary>Creates a migration runner for the given SQLite connection string.</summary>
    public MigrationRunner(string connectionString)
    {
        _connectionString = connectionString;
    }

    /// <inheritdoc/>
    public async Task<Result> MigrateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            // Ensure the migrations tracking table exists.
            using var createTableCmd = connection.CreateCommand();
            createTableCmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS schema_migrations (
                    version INTEGER PRIMARY KEY,
                    applied_at TEXT NOT NULL
                )";
            await createTableCmd.ExecuteNonQueryAsync(cancellationToken);

            // Determine which migrations have already been applied.
            var applied = new HashSet<int>();
            using var readCmd = connection.CreateCommand();
            readCmd.CommandText = "SELECT version FROM schema_migrations";
            using var reader = await readCmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                applied.Add(reader.GetInt32(0));
            }

            // Migrations to apply, in order.
            var migrations = new[]
            {
                new Migration(1, MigrationV1.Sql),
                new Migration(2, MigrationV2.Sql),
                new Migration(3, MigrationV3.Sql),
                new Migration(4, MigrationV4.Sql),
            };

            foreach (var migration in migrations)
            {
                if (applied.Contains(migration.Version))
                    continue;

                using var tx = connection.BeginTransaction();
                try
                {
                    using var cmd = connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = migration.Sql;
                    await cmd.ExecuteNonQueryAsync(cancellationToken);

                    using var insertCmd = connection.CreateCommand();
                    insertCmd.Transaction = tx;
                    insertCmd.CommandText = @"
                        INSERT INTO schema_migrations (version, applied_at)
                        VALUES (@version, @appliedAt)";
                    insertCmd.Parameters.AddWithValue("@version", migration.Version);
                    insertCmd.Parameters.AddWithValue("@appliedAt", DateTimeOffset.UtcNow.ToString("O"));
                    await insertCmd.ExecuteNonQueryAsync(cancellationToken);

                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }

            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ErrorCodes.MigrationFailed, $"Migration failed: {ex.Message}");
        }
    }

    /// <inheritdoc/>
    public async Task<bool> IsMigratedAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT COUNT(*) FROM schema_migrations WHERE version = @version";
            cmd.Parameters.AddWithValue("@version", LatestVersion);
            var count = Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken));
            return count > 0;
        }
        catch
        {
            return false;
        }
    }

    private readonly record struct Migration(int Version, string Sql);
}

/// <summary>
/// Schema migration version 2: adds the skill registry table.
/// </summary>
internal static class MigrationV2
{
    public const string Sql = @"
        CREATE TABLE IF NOT EXISTS skill_registry (
            skill_id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            description TEXT NOT NULL,
            version TEXT NOT NULL DEFAULT '',
            compatibility TEXT NOT NULL DEFAULT '',
            safety TEXT NOT NULL DEFAULT '',
            maintainability TEXT NOT NULL DEFAULT '',
            keywords TEXT NOT NULL DEFAULT '',
            approved INTEGER NOT NULL DEFAULT 0,
            created_utc TEXT NOT NULL,
            updated_utc TEXT NOT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_skill_registry_name ON skill_registry(name);
    ";
}

/// <summary>
    /// Schema migration version 3: adds the append-only task event log,
    /// approval records, workspace records, and recovery records. These are
    /// the durable audit/approval/recovery stores used by the core engine.
    /// </summary>
    internal static class MigrationV3
    {
        public const string Sql = @"
            CREATE TABLE IF NOT EXISTS task_events (
                event_id TEXT PRIMARY KEY,
                task_id TEXT NOT NULL REFERENCES tasks(task_id),
                from_status TEXT,
                to_status TEXT,
                event_type TEXT NOT NULL,
                actor TEXT,
                correlation_id TEXT,
                created_utc TEXT NOT NULL,
                details TEXT
            );

            CREATE TABLE IF NOT EXISTS approvals (
                approval_id TEXT PRIMARY KEY,
                task_id TEXT NOT NULL REFERENCES tasks(task_id),
                requested_by TEXT NOT NULL,
                requested_utc TEXT NOT NULL,
                decision TEXT NOT NULL,
                decided_by TEXT,
                decided_utc TEXT,
                reason TEXT,
                policy_details TEXT
            );

            CREATE TABLE IF NOT EXISTS workspaces (
                workspace_id TEXT PRIMARY KEY,
                task_id TEXT NOT NULL REFERENCES tasks(task_id),
                attempt_id TEXT,
                path TEXT NOT NULL,
                created_utc TEXT NOT NULL,
                created_by TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS recovery_records (
                recovery_id TEXT PRIMARY KEY,
                task_id TEXT NOT NULL REFERENCES tasks(task_id),
                detected_utc TEXT NOT NULL,
                reason TEXT NOT NULL,
                resolution TEXT NOT NULL,
                details TEXT
            );

            CREATE INDEX IF NOT EXISTS IX_task_events_task_id ON task_events(task_id, created_utc);
            CREATE INDEX IF NOT EXISTS IX_approvals_task_id ON approvals(task_id);
            CREATE INDEX IF NOT EXISTS IX_workspaces_task_id ON workspaces(task_id);
            CREATE INDEX IF NOT EXISTS IX_recovery_records_task_id ON recovery_records(task_id);
        ";
    }

/// <summary>
/// Schema migration version 1: initial tables for tasks, execution history,
/// and evidence bundles.
/// </summary>
internal static class MigrationV1
{
    public const string Sql = @"
        CREATE TABLE IF NOT EXISTS tasks (
            task_id TEXT PRIMARY KEY,
            correlation_id TEXT NOT NULL,
            status TEXT NOT NULL,
            role TEXT NOT NULL,
            description TEXT NOT NULL,
            workspace_path TEXT NOT NULL,
            target_branch TEXT,
            created_utc TEXT NOT NULL,
            updated_utc TEXT NOT NULL,
            workflow_id TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS execution_history (
            attempt_id TEXT PRIMARY KEY,
            task_id TEXT NOT NULL REFERENCES tasks(task_id),
            started_utc TEXT NOT NULL,
            completed_utc TEXT,
            outcome TEXT NOT NULL,
            exit_code INTEGER,
            error_code TEXT,
            message TEXT
        );

        CREATE TABLE IF NOT EXISTS evidence_bundles (
            bundle_id TEXT PRIMARY KEY,
            task_id TEXT NOT NULL REFERENCES tasks(task_id),
            attempt_id TEXT NOT NULL REFERENCES execution_history(attempt_id),
            created_utc TEXT NOT NULL,
            file_count INTEGER NOT NULL,
            total_bytes INTEGER NOT NULL
        );

        CREATE INDEX IF NOT EXISTS IX_execution_history_task_id ON execution_history(task_id);
        CREATE INDEX IF NOT EXISTS IX_evidence_bundles_task_id ON evidence_bundles(task_id);
    ";
}

/// <summary>
/// Schema migration version 4: adds the task dependencies table for persistent
/// dependency graphs used by TaskScheduler.
/// </summary>
internal static class MigrationV4
{
    public const string Sql = @"
        CREATE TABLE IF NOT EXISTS task_dependencies (
            workflow_id TEXT NOT NULL DEFAULT '',
            task_id TEXT NOT NULL,
            depends_on_task_id TEXT NOT NULL,
            created_utc TEXT NOT NULL,
            PRIMARY KEY (task_id, depends_on_task_id)
        );
        CREATE INDEX IF NOT EXISTS IX_task_dependencies_task_id ON task_dependencies(task_id);
        CREATE INDEX IF NOT EXISTS IX_task_dependencies_depends_on_task_id ON task_dependencies(depends_on_task_id);
    ";
}
