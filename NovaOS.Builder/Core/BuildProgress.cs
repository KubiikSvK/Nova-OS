namespace NovaOS.Builder.Core;

/// <summary>
/// Represents progress information for a build pipeline or step.
/// </summary>
public sealed record BuildProgress
{
    /// <summary>
    /// Gets the current step name being executed.
    /// </summary>
    public required string CurrentStep { get; init; }

    /// <summary>
    /// Gets the overall progress percentage (0-100).
    /// </summary>
    public required int PercentComplete { get; init; }

    /// <summary>
    /// Gets an optional detailed message about current progress.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Gets the number of steps completed so far.
    /// </summary>
    public required int StepsCompleted { get; init; }

    /// <summary>
    /// Gets the total number of steps in the pipeline.
    /// </summary>
    public required int TotalSteps { get; init; }

    /// <summary>
    /// Gets a value indicating whether the build is currently running.
    /// </summary>
    public required bool IsRunning { get; init; }

    /// <summary>
    /// Gets a value indicating whether the build has completed (successfully or not).
    /// </summary>
    public required bool IsCompleted { get; init; }

    /// <summary>
    /// Gets a value indicating whether the build completed successfully.
    /// </summary>
    public bool? IsSuccess { get; init; }

    /// <summary>
    /// Creates a progress update for a running step.
    /// </summary>
    public static BuildProgress Running(string currentStep, int percentComplete, int stepsCompleted, int totalSteps, string? message = null)
        => new() { CurrentStep = currentStep, PercentComplete = percentComplete, StepsCompleted = stepsCompleted, TotalSteps = totalSteps, Message = message, IsRunning = true, IsCompleted = false };

    /// <summary>
    /// Creates a progress update for a completed build.
    /// </summary>
    public static BuildProgress Completed(int totalSteps, bool isSuccess, string? message = null)
        => new() { CurrentStep = string.Empty, PercentComplete = 100, StepsCompleted = totalSteps, TotalSteps = totalSteps, Message = message, IsRunning = false, IsCompleted = true, IsSuccess = isSuccess };
}