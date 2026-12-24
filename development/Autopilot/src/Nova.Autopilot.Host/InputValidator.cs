namespace Nova.Autopilot.Host;

using Nova.Platform.Contracts;
using Nova.Platform.Security;

/// <summary>
/// Input validation shared by the task and skill endpoints.
/// Validates that workspace paths are absolute, exist, are not symlinks or
/// reparse points, and stay inside the approved root; and that target branch
/// names match the policy allowlist (per <c>ErrorCodes.TargetBranchNotAllowed</c>).
/// </summary>
public sealed class InputValidator
{
    private const int MaxDescriptionLength = 8192;
    private const int MaxTaskIdLength = 128;

    private static readonly string[] AllowedBranchPrefixes = ["autopilot/", "release/", "main", "master"];

    private readonly IPathValidator _pathValidator;

    /// <summary>
    /// Creates a validator using the platform path validator.
    /// </summary>
    public InputValidator(IPathValidator pathValidator)
    {
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
    }

    /// <summary>
    /// Validates a task creation request. Returns a result describing the first
    /// problem found, or success when the request is acceptable.
    /// </summary>
    public Result ValidateCreateTask(CreateTaskRequest request)
    {
        if (request is null)
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "Request body is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "Description is required.");
        }

        if (request.Description.Length > MaxDescriptionLength)
        {
            return Result.Failure(ErrorCodes.InvalidArgument,
                $"Description must be at most {MaxDescriptionLength} characters.");
        }

        if (string.IsNullOrWhiteSpace(request.WorkspacePath))
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "WorkspacePath is required.");
        }

        if (!Path.IsPathFullyQualified(request.WorkspacePath))
        {
            return Result.Failure(ErrorCodes.InvalidArgument,
                "WorkspacePath must be an absolute path.");
        }

        var workspace = _pathValidator.Validate(request.WorkspacePath);
        if (!workspace.Allowed)
        {
            return Result.Failure(ErrorCodes.PathOutsideWorkspace, workspace.Message);
        }

        if (!Directory.Exists(request.WorkspacePath))
        {
            return Result.Failure(ErrorCodes.InvalidArgument,
                $"WorkspacePath does not exist: {request.WorkspacePath}");
        }

        if (request.TargetBranch is not null && !IsAllowedBranch(request.TargetBranch))
        {
            return Result.Failure(ErrorCodes.TargetBranchNotAllowed,
                $"Target branch '{request.TargetBranch}' is not allowed. Allowed prefixes: "
                + string.Join(", ", AllowedBranchPrefixes));
        }

        return Result.Success();
    }

    /// <summary>
    /// Validates a task ID: non-empty and within a safe character/length bound so
    /// it can never be used to reach outside the intended lookup scope.
    /// </summary>
    public Result ValidateTaskId(string taskId)
    {
        if (string.IsNullOrWhiteSpace(taskId))
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "Task ID is required.");
        }

        if (taskId.Length > MaxTaskIdLength)
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "Task ID is too long.");
        }

        foreach (var character in taskId)
        {
            if (char.IsControl(character))
            {
                return Result.Failure(ErrorCodes.InvalidArgument, "Task ID contains control characters.");
            }
        }

        return Result.Success();
    }

    /// <summary>
    /// Validates a skill registry creation/update request.
    /// </summary>
    public Result ValidateSkill(string name, string description, string safety)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "Name is required.");
        }

        if (name.Length > 128)
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "Name must be at most 128 characters.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "Description is required.");
        }

        if (string.IsNullOrWhiteSpace(safety))
        {
            return Result.Failure(ErrorCodes.InvalidArgument, "Safety is required.");
        }

        return Result.Success();
    }

    private static bool IsAllowedBranch(string branch)
    {
        if (string.IsNullOrWhiteSpace(branch))
        {
            return false;
        }

        // Reject whitespace, control characters and shell/Git metacharacters that
        // Git ref names must not contain.
        foreach (var character in branch)
        {
            if (char.IsControl(character) || char.IsWhiteSpace(character))
            {
                return false;
            }
        }

        foreach (var forbidden in new[] { " ", "~", "^", ":", "?", "*", "[", "\\", "..", "@{" })
        {
            if (branch.Contains(forbidden, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return AllowedBranchPrefixes.Any(prefix =>
            branch.Equals(prefix, StringComparison.OrdinalIgnoreCase)
            || branch.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
}