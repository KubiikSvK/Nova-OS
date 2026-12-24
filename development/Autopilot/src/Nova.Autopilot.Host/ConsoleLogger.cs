namespace Nova.Autopilot.Host;

using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;

/// <summary>
/// A console implementation of <see cref="Nova.Platform.Diagnostics.ILogger"/> that emits
/// structured log events to standard output. All property values are redacted by
/// <see cref="Nova.Platform.Diagnostics.Redactor"/> before storage in the event.
/// </summary>
public sealed class ConsoleLogger : Nova.Platform.Diagnostics.ILogger
{
    private readonly LoggerOptions _options;

    /// <summary>Creates a console logger with the default options (Information minimum).</summary>
    public ConsoleLogger()
        : this(new LoggerOptions())
    {
    }

    /// <summary>Creates a console logger with the given options.</summary>
    public ConsoleLogger(LoggerOptions options)
    {
        _options = options;
    }

    /// <inheritdoc/>
    public bool IsEnabled(Severity severity) => severity >= _options.MinimumSeverity;

    /// <inheritdoc/>
    public void Log(LogEvent @event)
    {
        if (!IsEnabled(@event.Severity))
        {
            return;
        }

        var redacted = Redactor.Redact(@event.Properties);
        var properties = redacted.Count > 0
            ? " " + string.Join(" ", redacted.Select(kv => $"{kv.Key}={kv.Value}"))
            : string.Empty;

        var line = $"[{@event.TimestampUtc:O}] {@event.Severity,-11} {@event.Component}/{@event.EventName}: {@event.Message}{properties}";
        if (@event.Exception is not null)
        {
            line += $" | Exception: {@event.Exception}";
        }

        Console.WriteLine(line);
    }
}
