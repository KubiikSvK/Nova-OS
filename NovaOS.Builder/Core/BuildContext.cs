using System.Collections.Concurrent;

namespace NovaOS.Builder.Core;

/// <summary>
/// Default implementation of <see cref="IBuildContext"/>.
/// </summary>
public sealed class BuildContext : IBuildContext
{
    private readonly List<BuildStepResult> _stepResults = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildContext"/> class.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token for the build.</param>
    public BuildContext(CancellationToken cancellationToken = default)
    {
        BuildId = Guid.NewGuid();
        StartedAt = DateTimeOffset.UtcNow;
        SharedData = new ConcurrentDictionary<string, object?>();
        CancellationToken = cancellationToken;
    }

    /// <inheritdoc />
    public Guid BuildId { get; }

    /// <inheritdoc />
    public DateTimeOffset StartedAt { get; }

    /// <inheritdoc />
    public ConcurrentDictionary<string, object?> SharedData { get; }

    /// <inheritdoc />
    public IReadOnlyList<BuildStepResult> StepResults => _stepResults.AsReadOnly();

    /// <inheritdoc />
    public void AddStepResult(BuildStepResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        _stepResults.Add(result);
    }

    /// <inheritdoc />
    public T? GetData<T>(string key) where T : class
    {
        if (SharedData.TryGetValue(key, out var value) && value is T typedValue)
        {
            return typedValue;
        }
        return default;
    }

    /// <inheritdoc />
    public void SetData<T>(string key, T? value) where T : class
    {
        if (value is null)
        {
            SharedData.TryRemove(key, out _);
        }
        else
        {
            SharedData[key] = value;
        }
    }

    /// <inheritdoc />
    public bool IsCancellationRequested => CancellationToken.IsCancellationRequested;

    /// <inheritdoc />
    public CancellationToken CancellationToken { get; }
}