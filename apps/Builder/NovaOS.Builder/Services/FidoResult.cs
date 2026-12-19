namespace NovaOS.Builder.Services;

/// <summary>
/// Outcome of a Fido URL resolution attempt.
/// </summary>
public sealed class FidoResult
{
    public bool Success { get; init; }
    public string? Url { get; init; }
    public string? Error { get; init; }
    public int ExitCode { get; init; }
    public string StandardOutput { get; init; } = string.Empty;
    public string StandardError { get; init; } = string.Empty;
}