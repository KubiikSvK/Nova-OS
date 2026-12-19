using System.Diagnostics;

namespace NovaOS.Builder.Services;

public sealed class DefaultFidoProcessRunner : IFidoProcessRunner
{
    public async Task<FidoProcessResult> RunAsync(ProcessStartInfo startInfo, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var process = new Process { StartInfo = startInfo };
        try { process.Start(); }
        catch (Exception ex)
        {
            return new FidoProcessResult(-1, string.Empty, ex.Message, false, false);
        }
        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);
        bool timedOut = false;
        bool cancelled = false;
        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            if (cancellationToken.IsCancellationRequested) cancelled = true;
            else timedOut = true;
        }
        string stdout = await SafeRead(stdoutTask);
        string stderr = await SafeRead(stderrTask);
        int exit = process.HasExited ? process.ExitCode : -1;
        return new FidoProcessResult(exit, stdout, stderr, timedOut, cancelled);
    }

    private static async Task<string> SafeRead(Task<string> task)
    {
        try { return await task; }
        catch { return string.Empty; }
    }
}
