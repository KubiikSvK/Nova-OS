namespace Nova.Platform.Diagnostics;

/// <summary>
/// An in-memory implementation of <see cref="ILogger"/> useful for testing and
/// for capturing recent events during diagnostics. All properties are redacted
/// via <see cref="Redactor"/> before storage.
/// </summary>
public sealed class InMemoryLogger : ILogger
{
    private readonly object _lock = new();
    private readonly List<LogEvent> _events = new();
    private readonly Severity _minimumSeverity;

    /// <summary>Creates an in-memory logger.</summary>
    public InMemoryLogger(Severity minimumSeverity = Severity.Information)
    {
        _minimumSeverity = minimumSeverity;
    }

    /// <summary>All captured events, oldest first.</summary>
    public IReadOnlyList<LogEvent> Events
    {
        get
        {
            lock (_lock)
            {
                return _events.ToList().AsReadOnly();
            }
        }
    }

    /// <inheritdoc/>
    public bool IsEnabled(Severity severity) => severity >= _minimumSeverity;

    /// <inheritdoc/>
    public void Log(LogEvent @event)
    {
        if (!IsEnabled(@event.Severity))
        {
            return;
        }

        lock (_lock)
        {
            _events.Add(@event with { Properties = Redactor.Redact(@event.Properties) });
        }
    }

    /// <summary>Clears all captured events.</summary>
    public void Clear()
    {
        lock (_lock)
        {
            _events.Clear();
        }
    }

    /// <summary>Returns events at or above the given severity.</summary>
    public IReadOnlyList<LogEvent> EventsAtOrAbove(Severity severity)
    {
        lock (_lock)
        {
            return _events.Where(e => e.Severity >= severity).ToList().AsReadOnly();
        }
    }
}
