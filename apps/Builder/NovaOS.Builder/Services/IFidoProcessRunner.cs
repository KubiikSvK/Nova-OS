using System.Diagnostics;

namespace NovaOS.Builder.Services;

/// <summary>
/// Abstraction over process execution to allow unit testing of FidoProvider.
/// </summary>
public interface IFidoProcessRunner
{
    Task<FidoProcessResult> RunAsync(ProcessStartInfo startInfo, TimeSpan timeout, CancellationToken cancellationToken);
}

public sealed record FidoProcessResult(int ExitCode, string StandardOutput, string StandardError, bool TimedOut, bool Cancelled);
