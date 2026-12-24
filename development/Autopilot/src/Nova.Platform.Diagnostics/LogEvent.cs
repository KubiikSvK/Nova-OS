namespace Nova.Platform.Diagnostics;

/// <summary>
/// A structured, correlation-aware log event. All fields are safe for output:
/// secrets, authorization headers and environment dumps are redacted before
/// being stored in <see cref="Properties"/>.
/// </summary>
/// <param name="TimestampUtc">UTC timestamp of the event.</param>
/// <param name="Application">Application name.</param>
/// <param name="Component">Component or subsystem name.</param>
/// <param name="Version">Application version.</param>
/// <param name="Severity">Event severity.</param>
/// <param name="EventName">Event name.</param>
/// <param name="CorrelationId">Correlation ID for distributed tracing.</param>
/// <param name="OperationId">Operation/scope ID.</param>
/// <param name="Properties">Redacted, safe properties.</param>
/// <param name="Message">Human-readable message (already redacted).</param>
/// <param name="Exception">Exception type and message only; stack traces are not persisted.</param>
public readonly record struct LogEvent(
    DateTimeOffset TimestampUtc,
    string Application,
    string Component,
    string? Version,
    Severity Severity,
    string EventName,
    string? CorrelationId,
    string? OperationId,
    IReadOnlyDictionary<string, string> Properties,
    string Message,
    string? Exception)
{
    public LogEvent(
        DateTimeOffset timestampUtc,
        string application,
        string component,
        Severity severity,
        string eventName,
        string message,
        string? correlationId = null,
        string? operationId = null,
        IReadOnlyDictionary<string, string>? properties = null,
        string? version = null,
        string? exception = null)
        : this(timestampUtc, application, component, version, severity, eventName,
              correlationId, operationId, Redactor.Redact(properties), message, exception)
    {
    }
}
