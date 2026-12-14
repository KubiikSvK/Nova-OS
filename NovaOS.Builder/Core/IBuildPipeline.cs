using System.Collections.Generic;
using System.Threading;

namespace NovaOS.Builder.Core;

/// <summary>
/// Defines a build pipeline that executes a sequence of build steps.
/// </summary>
public interface IBuildPipeline
{
    /// <summary>
    /// Gets the unique name of this pipeline.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the display name for UI purposes (localized).
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// Gets a description of what this pipeline does.
    /// </summary>
    string Description { get; }

    /// <summary>
    /// Gets the ordered collection of build steps in this pipeline.
    /// </summary>
    IReadOnlyList<IBuildStep> Steps { get; }

    /// <summary>
    /// Executes the build pipeline asynchronously.
    /// </summary>
    /// <param name="context">The build context.</param>
    /// <param name="progress">Callback for reporting overall pipeline progress.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The final build context with all step results.</returns>
    Task<IBuildContext> ExecuteAsync(IBuildContext context, IProgress<BuildProgress>? progress, CancellationToken cancellationToken);

    /// <summary>
    /// Validates that the pipeline can be executed with the given context.
    /// </summary>
    /// <param name="context">The build context to validate against.</param>
    /// <returns>A validation result indicating whether the pipeline is ready to execute.</returns>
    Task<PipelineValidationResult> ValidateAsync(IBuildContext context);
}

/// <summary>
/// Represents the result of pipeline validation.
/// </summary>
public sealed record PipelineValidationResult
{
    /// <summary>
    /// Gets a value indicating whether the pipeline is valid for execution.
    /// </summary>
    public required bool IsValid { get; init; }

    /// <summary>
    /// Gets a collection of validation errors, if any.
    /// </summary>
    public IReadOnlyList<string> Errors { get; init; } = new List<string>();

    /// <summary>
    /// Gets a collection of validation warnings, if any.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = new List<string>();

    /// <summary>
    /// Creates a valid result.
    /// </summary>
    public static PipelineValidationResult Valid(IReadOnlyList<string>? warnings = null)
        => new() { IsValid = true, Warnings = warnings ?? new List<string>() };

    /// <summary>
    /// Creates an invalid result with errors.
    /// </summary>
    public static PipelineValidationResult Invalid(IReadOnlyList<string> errors, IReadOnlyList<string>? warnings = null)
        => new() { IsValid = false, Errors = errors, Warnings = warnings ?? new List<string>() };
}