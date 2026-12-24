namespace Nova.Platform.Contracts;

/// <summary>
/// Stable error codes used across NØVA Platform and Autopilot components.
/// These are intentionally fixed strings so that callers can branch on them reliably.
/// </summary>
public static class ErrorCodes
{
    /// <summary>The operation completed without error.</summary>
    public const string Success = "Success";

    /// <summary>A required argument was missing, null, or invalid.</summary>
    public const string InvalidArgument = "InvalidArgument";

    /// <summary>The requested resource or entity was not found.</summary>
    public const string NotFound = "NotFound";

    /// <summary>The operation is not allowed in the current state.</summary>
    public const string InvalidState = "InvalidState";

    /// <summary>A policy check denied the operation.</summary>
    public const string PolicyDenied = "PolicyDenied";

    /// <summary>The requested path escapes the allowed workspace boundary.</summary>
    public const string PathOutsideWorkspace = "PathOutsideWorkspace";

    /// <summary>A symlink or reparse point was rejected for security reasons.</summary>
    public const string ReparsePointRejected = "ReparsePointRejected";

    /// <summary>A process execution failed.</summary>
    public const string ProcessExecutionFailed = "ProcessExecutionFailed";

    /// <summary>A process exceeded its timeout.</summary>
    public const string ProcessTimedOut = "ProcessTimedOut";

    /// <summary>A process was cancelled by the caller.</summary>
    public const string ProcessCancelled = "ProcessCancelled";

    /// <summary>A process tree termination failed.</summary>
    public const string ProcessTreeTerminationFailed = "ProcessTreeTerminationFailed";

    /// <summary>Git command failed.</summary>
    public const string GitCommandFailed = "GitCommandFailed";

    /// <summary>The source repository is dirty and must not be modified.</summary>
    public const string SourceRepositoryDirty = "SourceRepositoryDirty";

    /// <summary>The target branch is not allowed (e.g. main).</summary>
    public const string TargetBranchNotAllowed = "TargetBranchNotAllowed";

    /// <summary>CLI adapter could not locate or launch the agent executable.</summary>
    public const string AgentNotFound = "AgentNotFound";

    /// <summary>The FreeLLMAPI gateway is unreachable.</summary>
    public const string GatewayUnreachable = "GatewayUnreachable";

    /// <summary>SQLite storage operation failed.</summary>
    public const string StorageFailed = "StorageFailed";

    /// <summary>Database migration failed.</summary>
    public const string MigrationFailed = "MigrationFailed";

    /// <summary>An agent reported a result that could not be verified independently.</summary>
    public const string UnverifiedAgentClaim = "UnverifiedAgentClaim";

    /// <summary>A review finding of critical or high severity is unresolved.</summary>
    public const string UnresolvedReviewFinding = "UnresolvedReviewFinding";

    /// <summary>Task retry budget exhausted.</summary>
    public const string RetryBudgetExhausted = "RetryBudgetExceeded";

    /// <summary>Task requires explicit owner authorization before proceeding.</summary>
    public const string OwnerAuthorizationRequired = "OwnerAuthorizationRequired";

    /// <summary>An unexpected exception occurred.</summary>
    public const string Exception = "Exception";
}
