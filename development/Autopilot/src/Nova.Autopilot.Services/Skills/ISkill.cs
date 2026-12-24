using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Skills;

/// <summary>
/// Interface for a skill that can be executed by the system.
/// </summary>
public interface ISkill
{
    /// <summary>
    /// Gets the definition of this skill.
    /// </summary>
    ISkillDefinition Definition { get; }

    /// <summary>
    /// Executes the skill with the provided input parameters.
    /// </summary>
    /// <param name="input">Input parameters for the skill execution.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>A task representing the skill execution result.</returns>
    Task<ExecutionResult> ExecuteAsync(SkillInput input, CancellationToken cancellationToken);

    /// <summary>
    /// Validates the input parameters against the skill definition.
    /// </summary>
    /// <param name="input">Input parameters to validate.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>A task representing the validation result.</returns>
    Task<ValidationResult> ValidateInputAsync(SkillInput input, CancellationToken cancellationToken);
}

/// <summary>
/// Represents the input parameters for a skill execution.
/// </summary>
public class SkillInput
{
    /// <summary>
    /// Dictionary of input parameter values.
    /// </summary>
    public Dictionary<string, object> Parameters { get; set; } = new();

    /// <summary>
    /// Additional context or metadata for the execution.
    /// </summary>
    public object? Context { get; set; }
}

/// <summary>
/// Represents the result of a skill execution.
/// </summary>
public class ExecutionResult
{
    /// <summary>
    /// Whether the execution was successful.
    /// </summary>
    public bool Succeeded { get; set; }

    /// <summary>
    /// The exit code of the executed process (if applicable).
    /// </summary>
    public int? ExitCode { get; set; }

    /// <summary>
    /// Standard output from the execution.
    /// </summary>
    public string? StandardOutput { get; set; }

    /// <summary>
    /// Standard error from the execution.
    /// </summary>
    public string? StandardError { get; set; }

    /// <summary>
    /// Any additional metadata or evidence from the execution.
    /// </summary>
    public object? Evidence { get; set; }

    /// <summary>
    /// The time taken for the execution.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// The timestamp of the execution completion.
    /// </summary>
    public DateTime CompletionTime { get; set; }

    /// <summary>
    /// Creates a successful execution result.
    /// </summary>
    public static ExecutionResult Success(string? standardOutput = null, int exitCode = 0)
    {
        return new ExecutionResult
        {
            Succeeded = true,
            ExitCode = exitCode,
            StandardOutput = standardOutput,
            StandardError = string.Empty,
            Evidence = null,
            Duration = TimeSpan.Zero,
            CompletionTime = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Creates a failed execution result.
    /// </summary>
    public static ExecutionResult Failure(string message, int exitCode = 1, string? standardError = null)
    {
        return new ExecutionResult
        {
            Succeeded = false,
            ExitCode = exitCode,
            StandardOutput = string.Empty,
            StandardError = standardError ?? message,
            Evidence = null,
            Duration = TimeSpan.Zero,
            CompletionTime = DateTime.UtcNow
        };
    }
}

/// <summary>
/// Represents the result of input validation.
/// </summary>
public class ValidationResult
{
    /// <summary>
    /// Whether the input is valid.
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// List of validation errors if invalid.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Creates a successful validation result.
    /// </summary>
    public static ValidationResult Success() => new();

    /// <summary>
    /// Creates a failed validation result with the given error message.
    /// </summary>
    public static ValidationResult Failure(string message)
    {
        return new ValidationResult
        {
            IsValid = false,
            Errors = new List<string> { message }
        };
    }
}