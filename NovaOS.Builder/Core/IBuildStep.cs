using System.Threading;

namespace NovaOS.Builder.Core;

/// <summary>
/// Represents a single step in a build pipeline.
/// </summary>
public interface IBuildStep
{
    /// <summary>
    /// Gets the unique name of this build step.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the display name for UI purposes (localized).
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// Gets a description of what this step does.
    /// </summary>
    string Description { get; }

    /// <summary>
    /// Gets the order/weight of this step in the pipeline.
    /// Lower values execute first.
    /// </summary>
    int Order { get; }

    /// <summary>
    /// Executes the build step asynchronously.
    /// </summary>
    /// <param name="context">The build context containing state shared between steps.</param>
    /// <param name="progress">Callback for reporting progress within this step.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The result of the step execution.</returns>
    Task<BuildStepResult> ExecuteAsync(IBuildContext context, IProgress<BuildProgress>? progress, CancellationToken cancellationToken);

    /// <summary>
    /// Determines whether this step should be executed given the current context.
    /// </summary>
    /// <param name="context">The build context.</param>
    /// <returns>True if the step should execute; otherwise, false.</returns>
    Task<bool> ShouldExecuteAsync(IBuildContext context);
}