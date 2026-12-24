using Nova.Platform.Contracts;
using Nova.Platform.Processes;

namespace Nova.Platform.Processes.Tests;

public class StreamingProcessRunnerTests
{
    private static ProcessExecutionPolicy Policy(TimeSpan timeout, params string[] environment) => new(
        WorkingDirectory: Path.GetTempPath(),
        Timeout: timeout,
        EnvironmentAllowlist: environment.Length == 0 ? null : environment);

    private sealed class RecordingSink : IProcessOutputSink
    {
        public readonly List<string> StandardOutput = new();
        public readonly List<string> StandardError = new();
        public readonly List<(int ExitCode, bool TimedOut, bool Cancelled)> Exits = new();

        public void OnStandardOutput(string chunk, AgentRunContext context) => StandardOutput.Add(chunk);

        public void OnStandardError(string chunk, AgentRunContext context) => StandardError.Add(chunk);

        public void OnProcessExited(AgentRunContext context, int exitCode, bool timedOut, bool cancelled)
            => Exits.Add((exitCode, timedOut, cancelled));
    }

    private static string TestHelperPath()
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "TestHelper.exe");
        if (File.Exists(exe))
            return exe;

        var dll = Path.Combine(AppContext.BaseDirectory, "TestHelper.dll");
        if (File.Exists(dll))
            return $"dotnet \"{dll}\"";

        return "dotnet TestHelper.dll";
    }

    [Fact]
    public async Task RunAsync_CapturesStandardOutputAndReturnsZeroExitCode()
    {
        var helper = TestHelperPath();
        var policy = Policy(TimeSpan.FromMinutes(1));
        var result = await new StreamingProcessRunner().RunAsync(helper, ["echo", "hello", "world"], policy);

        Assert.Equal(0, result.ExitCode);
        Assert.True(result.Succeeded);
        Assert.False(result.TimedOut);
        Assert.False(result.Cancelled);
        Assert.Null(result.ErrorCode);
        Assert.Contains("hello", result.StandardOutput);
        Assert.Contains("world", result.StandardOutput);
        Assert.Empty(result.StandardError);
    }

    [Fact]
    public async Task RunAsync_CapturesStandardError()
    {
        var helper = TestHelperPath();
        var policy = Policy(TimeSpan.FromMinutes(1));
        var result = await new StreamingProcessRunner().RunAsync(helper, ["echo-err", "error-message"], policy);

        Assert.Equal(0, result.ExitCode);
        Assert.True(result.Succeeded);
        Assert.Contains("error-message", result.StandardError);
        Assert.Empty(result.StandardOutput);
    }

    [Fact]
    public async Task RunAsync_CapturesBothStreams()
    {
        var helper = TestHelperPath();
        var policy = Policy(TimeSpan.FromMinutes(1));
        var result = await new StreamingProcessRunner().RunAsync(helper, ["echo-both", "shared-line"], policy);

        Assert.Equal(0, result.ExitCode);
        Assert.True(result.Succeeded);
        Assert.Contains("shared-line", result.StandardOutput);
        Assert.Contains("shared-line", result.StandardError);
    }

    [Fact]
    public async Task RunAsync_WithSink_ForwardsLiveOutputAndExitNotification()
    {
        var helper = TestHelperPath();
        var sink = new RecordingSink();
        var result = await new StreamingProcessRunner().RunAsync(
            helper, ["echo", "line-1", "line-2"], Policy(TimeSpan.FromMinutes(1)), sink);

        Assert.True(result.Succeeded);
        Assert.NotEmpty(sink.StandardOutput);
        Assert.Contains("line-1", string.Concat(sink.StandardOutput));
        Assert.Contains("line-2", string.Concat(sink.StandardOutput));
        Assert.Empty(sink.StandardError);
        Assert.Single(sink.Exits);
        Assert.Equal(0, sink.Exits[0].ExitCode);
        Assert.False(sink.Exits[0].TimedOut);
        Assert.False(sink.Exits[0].Cancelled);
    }

    [Fact]
    public async Task RunAsync_TimesOutAndCapturesPartialOutput()
    {
        var helper = TestHelperPath();
        var sink = new RecordingSink();
        // 50 lines at 20 ms each = ~1 s of output; 150 ms timeout elapses first.
        var policy = Policy(TimeSpan.FromMilliseconds(150));
        var result = await new StreamingProcessRunner().RunAsync(
            helper, ["partial", "50", "20"], policy, sink);

        Assert.True(result.TimedOut);
        Assert.False(result.Cancelled);
        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCodes.ProcessTimedOut, result.ErrorCode);
        // Partial output must have been captured before termination.
        Assert.NotEmpty(result.StandardOutput);
        Assert.Contains("line-", result.StandardOutput);
        // Sink observed the exit notification.
        Assert.Single(sink.Exits);
        Assert.True(sink.Exits[0].TimedOut);
    }

    [Fact]
    public async Task RunAsync_CancellationTerminatesProcessAndCapturesPartialOutput()
    {
        var helper = TestHelperPath();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        var sink = new RecordingSink();
        // "cancel" runs forever, emitting a line every 50 ms.
        var result = await new StreamingProcessRunner().RunAsync(
            helper, ["cancel"], Policy(TimeSpan.FromMinutes(1)), sink, cts.Token);

        Assert.True(result.Cancelled);
        Assert.False(result.TimedOut);
        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCodes.ProcessCancelled, result.ErrorCode);
        // Partial output must exist from before cancellation.
        Assert.NotEmpty(result.StandardOutput);
        Assert.Contains("running-", result.StandardOutput);
        Assert.Single(sink.Exits);
        Assert.True(sink.Exits[0].Cancelled);
    }

    [Fact]
    public async Task RunAsync_ReportsAgentNotFound_WhenExecutableMissing()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + "-does-not-exist.exe");
        var result = await new StreamingProcessRunner().RunAsync(
            missing, [], Policy(TimeSpan.FromMinutes(1)));

        Assert.Equal(ErrorCodes.AgentNotFound, result.ErrorCode);
        Assert.False(result.Succeeded);
        Assert.Equal(-1, result.ExitCode);
    }

    [Fact]
    public async Task RunAsync_RejectsNonPositiveTimeout()
    {
        var helper = TestHelperPath();
        var policy = Policy(TimeSpan.Zero);
        var result = await new StreamingProcessRunner().RunAsync(helper, ["echo", "hi"], policy);

        Assert.Equal(ErrorCodes.InvalidArgument, result.ErrorCode);
        Assert.False(result.Succeeded);
        Assert.Empty(result.StandardOutput);
        Assert.Empty(result.StandardError);
    }

    [Fact]
    public async Task RunAsync_UsesEnvironmentAllowlist()
    {
        var helper = TestHelperPath();
        var policy = new ProcessExecutionPolicy(
            Path.GetTempPath(),
            TimeSpan.FromMinutes(1),
            new[] { "TEST_ALLOWED_VAR" });
        Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", "allowed-value");

        try
        {
            var result = await new StreamingProcessRunner().RunAsync(
                helper, ["env", "TEST_ALLOWED_VAR"], policy);

            Assert.True(result.Succeeded);
            Assert.Contains("TEST_ALLOWED_VAR=allowed-value", result.StandardOutput);
        }
        finally
        {
            Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", null);
        }
    }

    [Fact]
    public async Task RunAsync_ArgumentsPassedVerbatimWithoutShellInterpretation()
    {
        var helper = TestHelperPath();
        var policy = Policy(TimeSpan.FromMinutes(1));
        // Arguments with spaces, shell metacharacters, and quote-like content.
        // If a shell were involved, these would be split or interpreted.
        var result = await new StreamingProcessRunner().RunAsync(
            helper,
            ["verbatim", "hello world", "foo&bar", "$(echo test)", "\"*quoted*\""], policy);

        Assert.True(result.Succeeded);
        var lines = result.StandardOutput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, lines.Length);
        Assert.Equal("hello world", lines[0]);
        Assert.Equal("foo&bar", lines[1]);
        Assert.Equal("$(echo test)", lines[2]);
        Assert.Equal("\"*quoted*\"", lines[3]);
    }

    [Fact]
    public async Task RunAsync_PropagatesNonZeroExitCode()
    {
        var helper = TestHelperPath();
        var policy = Policy(TimeSpan.FromMinutes(1));
        var result = await new StreamingProcessRunner().RunAsync(helper, ["exit", "42"], policy);

        Assert.Equal(42, result.ExitCode);
        Assert.False(result.Succeeded);
        Assert.False(result.TimedOut);
        Assert.False(result.Cancelled);
        Assert.Null(result.ErrorCode);
    }

    [Fact]
    public void AgentLaunch_CommandLineQuotesArgumentsWithSpaces()
    {
        var launch = new AgentLaunch(
            "claude",
            new[] { "-p", "--prompt", "write a file named hello world.txt" },
            "/tmp/work");

        Assert.Contains("\"write a file named hello world.txt\"", launch.CommandLine);
    }

    [Fact]
    public async Task AgentRunResult_FromFailure_PreservesAttemptedArgumentsForDiagnostics()
    {
        var result = AgentRunResult.FromFailure(
            ErrorCodes.AgentNotFound,
            "agent not installed",
            AgentProviderId.ClaudeCode,
            "/missing/claude",
            new[] { "--version" },
            "/tmp/work");

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCodes.AgentNotFound, result.ErrorCode);
        Assert.Equal("/missing/claude", result.Executable);
        Assert.Equal(["--version"], result.Arguments);
    }
}
