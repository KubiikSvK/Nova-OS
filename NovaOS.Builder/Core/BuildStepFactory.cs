using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace NovaOS.Builder.Core;

/// <summary>
/// DI-based implementation of <see cref="IBuildStepFactory"/>.
/// </summary>
public sealed class BuildStepFactory : IBuildStepFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ConcurrentDictionary<string, Type> _stepTypes = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildStepFactory"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider for resolving step instances.</param>
    public BuildStepFactory(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    /// <summary>
    /// Registers a build step type.
    /// </summary>
    /// <typeparam name="TStep">The step type to register.</typeparam>
    /// <param name="name">Optional custom name; defaults to the type name.</param>
    public void RegisterStep<TStep>(string? name = null) where TStep : IBuildStep
    {
        var stepName = name ?? typeof(TStep).Name;
        _stepTypes[stepName] = typeof(TStep);
    }

    /// <inheritdoc />
    public IBuildStep? CreateStep(string stepTypeName)
    {
        if (_stepTypes.TryGetValue(stepTypeName, out var type))
        {
            return _serviceProvider.GetService(type) as IBuildStep;
        }
        return null;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetAvailableStepTypes() => [.. _stepTypes.Keys];
}