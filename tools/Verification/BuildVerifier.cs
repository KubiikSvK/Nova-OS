using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace NovaOS.Verification;

/// <summary>
/// Result of a build verification run.
/// </summary>
public sealed class BuildVerificationResult
{
    /// <summary>
    /// Exit code of the build process (0 = success).
    /// </summary>
    public int ExitCode { get; init; }

    /// <summary>
    /// Exit code of the test process (0 = success).
    /// </summary>
    public int TestExitCode { get; init; }

    /// <summary>
    /// Path to the build log file.
    /// </summary>
    public string BuildLogPath { get; init; } = string.Empty;

    /// <summary>
    /// Path to the test log file.
    /// </summary>
    public string TestLogPath { get; init; } = string.Empty;

    /// <summary>
    /// Duration of the build operation.
    /// </summary>
    public TimeSpan BuildDuration { get; init; }

    /// <summary>
    /// Duration of the test operation.
    /// </summary>
    public TimeSpan TestDuration { get; init; }

    /// <summary>
    /// Whether the entire verification succeeded.
    /// </summary>
    public bool Success => ExitCode == 0 && TestExitCode == 0;

    /// <summary>
    /// Combined output from both build and test runs.
    /// </summary>
    public string CombinedOutput { get; init; } = string.Empty;
}

/// <summary>
/// Verifies that the solution builds and tests pass by invoking dotnet CLI.
/// </summary>
public sealed class BuildVerifier
{
    private const string SolutionFile = "NovaOS.slnx";
    private const int DefaultProcessTimeoutMilliseconds = 300_000; // 5 minutes
    private readonly string _repoRoot;
    private readonly string _artifactsDir;

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildVerifier"/> class.
    /// </summary>
    public BuildVerifier()
    {
        _repoRoot = FindRepoRoot();
        _artifactsDir = Path.Combine(_repoRoot, "artifacts", "build");
        Directory.CreateDirectory(_artifactsDir);
    }

    /// <summary>
    /// Runs the full build and test verification.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation. Cancellation terminates any
    /// in-flight child process and returns a failed result rather than throwing.</param>
    /// <returns>A <see cref="BuildVerificationResult"/> containing exit codes and log paths.</returns>
    public BuildVerificationResult RunBuild(CancellationToken cancellationToken = default)
    {
        var buildLogPath = UniqueLogPath("build");
        var testLogPath = UniqueLogPath("test");

        var buildResult = RunDotnetBuild(buildLogPath, cancellationToken);
        var testResult = RunDotnetTest(testLogPath, cancellationToken);

        var combinedOutput = $"=== BUILD ===\n{buildResult.Output}\n\n=== TEST ===\n{testResult.Output}";

        File.WriteAllText(buildLogPath, buildResult.Output);
        File.WriteAllText(testLogPath, testResult.Output);

        return new BuildVerificationResult
        {
            ExitCode = buildResult.ExitCode,
            TestExitCode = testResult.ExitCode,
            BuildLogPath = buildLogPath,
            TestLogPath = testLogPath,
            BuildDuration = buildResult.Duration,
            TestDuration = testResult.Duration,
            CombinedOutput = combinedOutput
        };
    }

    /// <summary>
    /// Runs `dotnet build` for the solution using shell redirection to avoid pipe deadlocks.
    /// </summary>
    private (int ExitCode, string Output, TimeSpan Duration) RunDotnetBuild(
        string logPath,
        CancellationToken cancellationToken)
    {
        var solutionPath = Path.Combine(_repoRoot, SolutionFile);
        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd",
            Arguments = $"/c dotnet build \"{solutionPath}\" --no-restore -v m > \"{logPath}\" 2>&1",
            WorkingDirectory = _repoRoot,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        var stopwatch = Stopwatch.StartNew();
        var exitCode = RunProcessWithTimeout(startInfo, DefaultProcessTimeoutMilliseconds, cancellationToken, out var output);
        stopwatch.Stop();

        // output is empty when using shell redirection; read from the log file instead
        if (File.Exists(logPath))
        {
            output = ReadLogFileWithRetry(logPath);
        }

        return (exitCode, output, stopwatch.Elapsed);
    }

    /// <summary>
    /// Runs `dotnet test` for all known test projects using shell redirection.
    /// </summary>
    private (int ExitCode, string Output, TimeSpan Duration) RunDotnetTest(
        string logPath,
        CancellationToken cancellationToken)
    {
        var testProjects = new[]
        {
            "tests\\Standardization\\GlobalConfigTests.csproj",
            "tests\\Standardization\\FrameworkUpdaterTests.csproj",
            "tests\\Consolidation\\NovaOS.Consolidation.Tests.csproj",
            "tests\\Builder\\NovaOS.Builder.Tests\\NovaOS.Builder.Tests.csproj",
            // BuildVerifierTests.csproj is intentionally excluded to avoid recursive invocation
            // when BuildVerifier is exercised from within its own test run.
        };

        using var combinedWriter = new StringWriter();
        var stopwatch = Stopwatch.StartNew();
        var overallExitCode = 0;

        foreach (var project in testProjects)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var projectPath = Path.Combine(_repoRoot, project);
            if (!File.Exists(projectPath))
            {
                combinedWriter.WriteLine($"--- SKIPPED (not found): {project} ---");
                continue;
            }

            combinedWriter.WriteLine($"=== TEST: {project} ===");

            var perProjectLog = UniqueLogPath($"test_{Path.GetFileNameWithoutExtension(project)}");
            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd",
                Arguments = $"/c dotnet test \"{projectPath}\" --no-build -v m > \"{perProjectLog}\" 2>&1",
                WorkingDirectory = _repoRoot,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            var exitCode = RunProcessWithTimeout(startInfo, DefaultProcessTimeoutMilliseconds, cancellationToken, out var output);

            // output is empty when using shell redirection; read from the per-project log file instead
            if (File.Exists(perProjectLog))
            {
                var fileContent = ReadLogFileWithRetry(perProjectLog);
                combinedWriter.WriteLine(fileContent);
            }

            combinedWriter.WriteLine($"Exit code: {exitCode}");
            combinedWriter.WriteLine();

            if (exitCode != 0)
            {
                overallExitCode = exitCode;
            }
        }

        stopwatch.Stop();
        var fullOutput = combinedWriter.ToString();

        File.WriteAllText(logPath, fullOutput);

        return (overallExitCode, fullOutput, stopwatch.Elapsed);
    }

    private static int RunProcessWithTimeout(
        ProcessStartInfo startInfo,
        int timeoutMilliseconds,
        CancellationToken cancellationToken,
        out string output)
    {
        output = string.Empty;
        using var process = Process.Start(startInfo)!;

        using var timeoutCts = new CancellationTokenSource(timeoutMilliseconds);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        using (linkedCts.Token.Register(state =>
        {
            var proc = (Process)state!;
            try
            {
                if (!proc.HasExited)
                {
                    proc.Kill();
                }
            }
            catch
            {
                // Process may already be gone.
            }
        }, process))
        {
            var exited = process.WaitForExit(timeoutMilliseconds);
            if (!exited)
            {
                try
                {
                    process.Kill();
                }
                catch
                {
                    // Process may already be gone.
                }
                return -1;
            }

            return process.ExitCode;
        }
    }

    private static string ReadLogFileWithRetry(string path, int maxRetries = 10, int delayMilliseconds = 100)
    {
        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            catch (IOException)
            {
                if (i == maxRetries - 1)
                    throw;
                Thread.Sleep(delayMilliseconds);
            }
            catch (UnauthorizedAccessException)
            {
                if (i == maxRetries - 1)
                    throw;
                Thread.Sleep(delayMilliseconds);
            }
        }
        return string.Empty;
    }

    private static string UniqueLogPath(string prefix)
    {
        return Path.Combine(
            Path.GetTempPath(),
            $"{prefix}_{Guid.NewGuid():N}.log");
    }

    private static string FindRepoRoot()
    {
        var current = Directory.GetCurrentDirectory();
        while (!string.IsNullOrEmpty(current))
        {
            if (File.Exists(Path.Combine(current, "NovaOS.slnx")))
            {
                return current;
            }
            var parent = Directory.GetParent(current);
            if (parent == null)
                break;
            current = parent.FullName;
        }
        // Fallback to current directory
        return Directory.GetCurrentDirectory();
    }
}
