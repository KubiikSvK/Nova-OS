using System;
using Xunit;
using Nova.Platform.Contracts;
using Nova.Platform.Processes;

namespace Nova.Platform.Processes.Tests;

public class EnvironmentAllowlistTests
{
        [Fact]
    public async Task EmptyAllowlist_DeniesAllParentVars()
    {
        var helper = Path.Combine(AppContext.BaseDirectory, "TestHelper.exe");
        if (!File.Exists(helper)) return;

        Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", "allowed-value");
        try
        {
            var policy = new ProcessExecutionPolicy(
                Path.GetTempPath(), TimeSpan.FromMinutes(1), Array.Empty<string>());
            var result = await new StreamingProcessRunner().RunAsync(
                helper, ["env", "TEST_ALLOWED_VAR"], policy);

            Assert.DoesNotContain("allowed-value", result.StandardOutput);
        }
        finally
        {
            Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", null);
        }
    }

    [Fact]
    public async Task NullAllowlist_DeniesAllParentVars()
    {
        var helper = Path.Combine(AppContext.BaseDirectory, "TestHelper.exe");
        if (!File.Exists(helper)) return;

        Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", "allowed-value");
        try
        {
            var policy = new ProcessExecutionPolicy(
                Path.GetTempPath(), TimeSpan.FromMinutes(1), null);
            var result = await new StreamingProcessRunner().RunAsync(
                helper, ["env", "TEST_ALLOWED_VAR"], policy);

            Assert.DoesNotContain("allowed-value", result.StandardOutput);
        }
        finally
        {
            Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", null);
        }
    }

    [Fact]
    public async Task AllowedVarVisible_SecretVarsHidden()
    {
        var helper = Path.Combine(AppContext.BaseDirectory, "TestHelper.exe");
        if (!File.Exists(helper)) return;

        Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", "allowed-value");
        Environment.SetEnvironmentVariable("TEST_SECRET_KEY", "super-secret-value-12345");
        try
        {
            var policy = new ProcessExecutionPolicy(
                Path.GetTempPath(), TimeSpan.FromMinutes(1),
                new[] { "TEST_ALLOWED_VAR" });
            var result = await new StreamingProcessRunner().RunAsync(
                helper, ["env", "TEST_ALLOWED_VAR", "TEST_SECRET_KEY"], policy);

            Assert.Contains("TEST_ALLOWED_VAR=allowed-value", result.StandardOutput);
            Assert.DoesNotContain("super-secret-value-12345", result.StandardOutput);
        }
        finally
        {
            Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", null);
            Environment.SetEnvironmentVariable("TEST_SECRET_KEY", null);
        }
    }

    [Fact]
    public async Task InvalidAllowlistEntry_FailsClosed()
    {
        var helper = Path.Combine(AppContext.BaseDirectory, "TestHelper.exe");
        if (!File.Exists(helper)) return;

        var policy = new ProcessExecutionPolicy(
            Path.GetTempPath(), TimeSpan.FromMinutes(1),
            new[] { "", "BAD NAME", "LD_PRELOAD" });
        var result = await new StreamingProcessRunner().RunAsync(
            helper, ["echo", "hi"], policy);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCodes.InvalidArgument, result.ErrorCode);
    }

    [Fact]
    public async Task PathBaseline_Regression_PathPresentWhenAllowed()
    {
        var helper = Path.Combine(AppContext.BaseDirectory, "TestHelper.exe");
        if (!File.Exists(helper)) return;

        var policy = ProcessExecutionPolicy.WithSecureBaseline(Path.GetTempPath());
        var result = await new StreamingProcessRunner().RunAsync(
            helper, ["env", "PATH"], policy);

        Assert.True(result.Succeeded);
        Assert.Contains("PATH=", result.StandardOutput);
    }
}