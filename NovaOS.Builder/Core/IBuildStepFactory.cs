using System.Collections.Generic;

namespace NovaOS.Builder.Core;

/// <summary>
/// Factory for creating build steps, enabling DI-based step registration.
/// </summary>
public interface IBuildStepFactory
{
    /// <summary>
    /// Creates a build step by its type name.
    /// </summary>
    /// <param name="stepTypeName">The type name of the step to create.</param>
    /// <returns>The created build step, or null if not found.</returns>
    IBuildStep? CreateStep(string stepTypeName);

    /// <summary>
    /// Gets all available step type names.
    /// </summary>
    /// <returns>Collection of available step type names.</returns>
    IReadOnlyList<string> GetAvailableStepTypes();
}

/// <summary>
/// Factory for creating build pipelines.
/// </summary>
public interface IBuildPipelineFactory
{
    /// <summary>
    /// Creates a build pipeline by its name.
    /// </summary>
    /// <param name="pipelineName">The name of the pipeline to create.</param>
    /// <returns>The created build pipeline, or null if not found.</returns>
    IBuildPipeline? CreatePipeline(string pipelineName);

    /// <summary>
    /// Gets all available pipeline names.
    /// </summary>
    /// <returns>Collection of available pipeline names.</returns>
    IReadOnlyList<string> GetAvailablePipelineNames();
}