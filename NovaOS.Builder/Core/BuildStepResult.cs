namespace NovaOS.Builder.Core;

/// <summary>
/// Represents the result of a build step execution.
/// </summary>
public sealed record BuildStepResult
{
    /// <summary>
    /// Gets a value indicating whether the step completed successfully.
    /// </summary>
    public required bool IsSuccess { get; init; }

    /// <summary>
    /// Gets the step name for identification.
    /// </summary>
    public required string StepName { get; init; }

    /// <summary>
    /// Gets an optional message describing the result.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Gets an optional exception if the step failed.
    /// </summary>
    public Exception? Exception { get; init; }

    /// <summary>
    /// Gets additional metadata associated with the result.
    /// </summary>
    public IReadOnlyDictionary<string, object?> Metadata { get; init; } = new Dictionary<string, object?>();

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    public static BuildStepResult Success(string stepName, string? message = null, IReadOnlyDictionary<string, object?>? metadata = null)
        => new() { IsSuccess = true, StepName = stepName, Message = message, Metadata = metadata ?? new Dictionary<string, object?>() };

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    public static BuildStepResult Failure(string stepName, string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? metadata = null)
        => new() { IsSuccess = false, StepName = stepName, Message = message, Exception = exception, Metadata = metadata ?? new Dictionary<string, object?>() };
}