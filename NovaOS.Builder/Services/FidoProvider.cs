using System.Diagnostics;
using System.Text.RegularExpressions;

namespace NovaOS.Builder.Services;

/// <summary>
/// Runs the pinned Fido.ps1 script in a separate PowerShell process to resolve a single
/// official Windows ISO download URL. Fido's internal BITS downloader is never invoked.
/// The bundled script is integrity-checked (SHA-256) before every invocation.
/// </summary>
public sealed class FidoProvider : IFidoProvider
{
    private readonly FidoOptions _options;
    private readonly IFidoProcessRunner _runner;
    private readonly IFidoIntegrityVerifier _integrityVerifier;
    private static readonly Regex UrlRegex = new(@"^https?://\S+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public FidoProvider(FidoOptions options) : this(options, new DefaultFidoProcessRunner(), new DefaultFidoIntegrityVerifier()) { }

    public FidoProvider(FidoOptions options, IFidoProcessRunner runner) : this(options, runner, new DefaultFidoIntegrityVerifier()) { }

    public FidoProvider(FidoOptions options, IFidoProcessRunner runner, IFidoIntegrityVerifier integrityVerifier)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        _integrityVerifier = integrityVerifier ?? throw new ArgumentNullException(nameof(integrityVerifier));
    }

    public async Task<FidoResult> ResolveUrlAsync(
        string windowsVersion,
        string edition,
        string language,
        string architecture,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ScriptPath))
            return Fail("Fido script path is not configured.", -1, string.Empty, string.Empty);

        if (!File.Exists(_options.ScriptPath))
            return Fail($"Fido script not found: {_options.ScriptPath}", -1, string.Empty, string.Empty);

        bool integrityOk;
        try
        {
            integrityOk = await _integrityVerifier.VerifyAsync(_options.ScriptPath, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return Fail("Fido integrity verification was cancelled.", -1, string.Empty, string.Empty);
        }
        if (!integrityOk)
            return Fail($"Fido script integrity check failed. Expected SHA-256: {_integrityVerifier.TrustedHash}. The bundled Fido.ps1 may be tampered or outdated.", -1, string.Empty, string.Empty);

        var psi = new ProcessStartInfo
        {
            FileName = _options.PowerShellPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var arg in BuildArguments(windowsVersion, edition, language, architecture))
        {
            psi.ArgumentList.Add(arg);
        }

        FidoProcessResult result;
        try
        {
            result = await _runner.RunAsync(psi, _options.Timeout, cancellationToken);
        }
        catch (Exception ex)
        {
            return Fail($"Failed to start PowerShell: {ex.Message}", -1, string.Empty, string.Empty);
        }

        if (result.Cancelled)
            return Fail("Fido resolution was cancelled.", -1, result.StandardOutput, result.StandardError);

        if (result.TimedOut)
            return Fail($"Fido resolution timed out after {_options.Timeout}.", -1, result.StandardOutput, result.StandardError);

        if (result.ExitCode == -1 && !string.IsNullOrEmpty(result.StandardError) && result.StandardError.Contains("not found", StringComparison.OrdinalIgnoreCase))
            return Fail($"Failed to start PowerShell: {result.StandardError}", -1, string.Empty, string.Empty);

        string stdout = result.StandardOutput;
        string stderr = result.StandardError;

        if (result.ExitCode != 0)
        {
            string error = result.ExitCode switch
            {
                3 => "Fido could not reach Microsoft download servers or retrieve available languages/links (exit code 3). Check network connectivity.",
                _ => $"Fido exited with code {result.ExitCode}.",
            };
            return new FidoResult
            {
                Success = false,
                Error = error,
                ExitCode = result.ExitCode,
                StandardOutput = stdout,
                StandardError = stderr,
            };
        }

        var lines = stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        var urls = lines.Where(l => UrlRegex.IsMatch(l)).ToList();

        if (urls.Count == 0)
            return new FidoResult
            {
                Success = false,
                Error = "Fido did not return a valid URL.",
                ExitCode = result.ExitCode,
                StandardOutput = stdout,
                StandardError = stderr,
            };

        if (urls.Count > 1)
            return new FidoResult
            {
                Success = false,
                Error = "Fido returned multiple URLs; expected exactly one.",
                ExitCode = result.ExitCode,
                StandardOutput = stdout,
                StandardError = stderr,
            };

        return new FidoResult
        {
            Success = true,
            Url = urls[0],
            ExitCode = result.ExitCode,
            StandardOutput = stdout,
            StandardError = stderr,
        };
    }

    private IEnumerable<string> BuildArguments(string windowsVersion, string edition, string language, string architecture)
    {
        yield return "-NoProfile";
        yield return "-ExecutionPolicy";
        yield return "Bypass";
        yield return "-File";
        yield return _options.ScriptPath;
        yield return "-GetUrl";
        yield return "-Win";
        yield return windowsVersion;
        yield return "-Ed";
        yield return edition;
        yield return "-Lang";
        yield return language;
        yield return "-Arch";
        yield return architecture;
    }

    private static FidoResult Fail(string error, int exitCode, string stdout, string stderr) =>
        new FidoResult { Success = false, Error = error, ExitCode = exitCode, StandardOutput = stdout, StandardError = stderr };
}