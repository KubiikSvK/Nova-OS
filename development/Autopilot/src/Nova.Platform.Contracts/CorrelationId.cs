namespace Nova.Platform.Contracts;

/// <summary>
/// An immutable, correlation-aware identifier for operations, tasks, attempts, and events.
/// </summary>
public readonly record struct CorrelationId(string Value) : IFormattable
{
    /// <summary>Creates a new correlation ID from a GUID.</summary>
    public static CorrelationId New() => new(Guid.NewGuid().ToString("N"));

    /// <summary>Creates a correlation ID from a string. Throws if the string is null or whitespace.</summary>
    public static CorrelationId From(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Correlation ID cannot be null or whitespace.", nameof(value));
        return new(value);
    }

    public override string ToString() => Value;

    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => Value;
}
