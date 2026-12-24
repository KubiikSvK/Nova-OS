namespace Nova.Platform.Diagnostics;

/// <summary>
/// Structured, correlation-aware logging abstraction. Implementations must redact
/// secrets before persisting or emitting log events.
/// </summary>
public interface ILogger
{
    /// <summary>Emits a log event.</summary>
    void Log(LogEvent @event);

    /// <summary>Whether the given severity is enabled.</summary>
    bool IsEnabled(Severity severity);
}

/// <summary>
/// Minimum severity threshold for a logger. Events below <see cref="MinimumSeverity"/>
/// are not emitted.
/// </summary>
/// <param name="MinimumSeverity">The lowest severity that will be logged.</param>
public readonly record struct LoggerOptions(Severity MinimumSeverity = Severity.Information);
