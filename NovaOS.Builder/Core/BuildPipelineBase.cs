using System.Collections.Generic;
using System.Threading;

namespace NovaOS.Builder.Core;

/// <summary>
/// Base implementation of <see cref="IBuildPipeline"/> providing common execution logic.
/// </summary>
public abstract class BuildPipelineBase : IBuildPipeline
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BuildPipelineBase"/> class.
    /// </summary>
    /// <param name="name">The unique name of the pipeline.</param>
    /// <param name="displayName">The display name for UI purposes.</param>
    /// <param name="description">A description of what this pipeline does.</param>
    /// <param name="steps">The ordered collection of build steps.</param>
    protected BuildPipelineBase(string name, string displayName, string description, IEnumerable<IBuildStep> steps)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(steps);

        Name = name;
        DisplayName = displayName;
        Description = description;
        Steps = [.. steps.OrderBy(s => s.Order)];
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public string DisplayName { get; }

    /// <inheritdoc />
    public string Description { get; }

    /// <inheritdoc />
    public IReadOnlyList<IBuildStep> Steps { get; }

    /// <inheritdoc />
    public virtual async Task<IBuildContext> ExecuteAsync(IBuildContext context, IProgress<BuildProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var totalSteps = Steps.Count;
        var completedSteps = 0;

        progress?.Report(BuildProgress.Running(DisplayName, 0, 0, totalSteps, "Starting pipeline..."));

        foreach (var step in Steps)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (context.IsCancellationRequested)
            {
                break;
            }

            var shouldExecute = await step.ShouldExecuteAsync(context).ConfigureAwait(false);
            if (!shouldExecute)
            {
                progress?.Report(BuildProgress.Running(step.DisplayName, CalculatePercent(completedSteps, totalSteps), completedSteps, totalSteps, "Skipped"));
                completedSteps++;
                continue;
            }

            progress?.Report(BuildProgress.Running(step.DisplayName, CalculatePercent(completedSteps, totalSteps), completedSteps, totalSteps, step.Description));

            var stepProgress = new Progress<BuildProgress>(p =>
            {
                var overallPercent = CalculatePercent(completedSteps, totalSteps) + p.PercentComplete / totalSteps;
                progress?.Report(BuildProgress.Running(p.CurrentStep, overallPercent, completedSteps, totalSteps, p.Message));
            });

            BuildStepResult result;
            try
            {
                result = await step.ExecuteAsync(context, stepProgress, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested || context.IsCancellationRequested)
            {
                progress?.Report(BuildProgress.Completed(totalSteps, false, "Build cancelled"));
                return context;
            }

            context.AddStepResult(result);
            completedSteps++;

            if (!result.IsSuccess)
            {
                progress?.Report(BuildProgress.Completed(totalSteps, false, $"Failed at step: {step.DisplayName} - {result.Message}"));
                return context;
            }
        }

        var success = context.StepResults.All(r => r.IsSuccess);
        progress?.Report(BuildProgress.Completed(totalSteps, success, success ? "Build completed successfully" : "Build completed with errors"));
        return context;
    }

    /// <inheritdoc />
    public virtual async Task<PipelineValidationResult> ValidateAsync(IBuildContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var errors = new List<string>();
        var warnings = new List<string>();

        if (Steps.Count == 0)
        {
            warnings.Add("Pipeline has no steps defined.");
        }

        foreach (var step in Steps)
        {
            var shouldExecute = await step.ShouldExecuteAsync(context).ConfigureAwait(false);
            if (!shouldExecute)
            {
                warnings.Add($"Step '{step.DisplayName}' will be skipped based on current context.");
            }
        }

        return errors.Count > 0
            ? PipelineValidationResult.Invalid(errors, warnings)
            : PipelineValidationResult.Valid(warnings);
    }

    private static int CalculatePercent(int completed, int total) => total > 0 ? (completed * 100) / total : 0;
}