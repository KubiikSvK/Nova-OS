using System.Collections.Concurrent;

namespace NovaOS.Builder.Core;

/// <summary>
/// Provides shared state and services for build pipeline execution.
/// </summary>
public interface IBuildContext
{
    /// <summary>
    /// Gets the unique identifier for this build session.
    /// </summary>
    Guid BuildId { get; }

    /// <summary>
    /// Gets the timestamp when the build started.
    /// </summary>
    DateTimeOffset StartedAt { get; }

    /// <summary>
    /// Gets a thread-safe dictionary for sharing arbitrary data between steps.
    /// </summary>
    ConcurrentDictionary<string, object?> SharedData { get; }

    /// <summary>
    /// Gets the collection of results from executed steps.
    /// </summary>
    IReadOnlyList<BuildStepResult> StepResults { get; }

    /// <summary>
    /// Adds a step result to the context.
    /// </summary>
    /// <param name="result">The step result to add.</param>
    void AddStepResult(BuildStepResult result);

    /// <summary>
    /// Gets a value from shared data, or default if not found.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="key">The key to look up.</param>
    /// <returns>The value if found and of type T; otherwise, default.</returns>
    T? GetData<T>(string key) where T : class;

    /// <summary>
    /// Sets a value in shared data.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="key">The key to store under.</param>
    /// <param name="value">The value to store.</param>
    void SetData<T>(string key, T? value) where T : class;

    /// <summary>
    /// Gets a value indicating whether the build has been cancelled.
    /// </summary>
    bool IsCancellationRequested { get; }

    /// <summary>
    /// Gets the cancellation token for the build.
    /// </summary>
    CancellationToken CancellationToken { get; }
}