using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nova.Autopilot.Host;
using Nova.Platform.Contracts;
using Nova.Platform.Processes;

namespace Nova.Autopilot.Host.Tests;

[TestClass]
public class SkillWorkflowEnvironmentIsolationTests : IDisposable
{
    private readonly string _testHelperPath;

    public SkillWorkflowEnvironmentIsolationTests()
    {
        _testHelperPath = Path.Combine(AppContext.BaseDirectory, "TestHelper.exe");
        if (!File.Exists(_testHelperPath))
            _testHelperPath = "dotnet " + Path.Combine(AppContext.BaseDirectory, "TestHelper.dll");
    }

    [TestMethod]
    public async Task ExecuteAsync_WithSecureBaseline_DoesNotLeakSecrets()
    {
        // Ensure a secret is in the parent env.
        Environment.SetEnvironmentVariable("TEST_SECRET_KEY", "super-secret-value-12345");
        try
        {
            // We cannot invoke SkillWorkflow.ExecuteAsync directly here because it
            // requires the full DI container (storage, task service, etc.).
            // Instead, we verify the runner does the right thing with the baseline.
            var helper = _testHelperPath;
            var policy = ProcessExecutionPolicy.WithSecureBaseline(Path.GetTempPath());
            var result = await new StreamingProcessRunner().RunAsync(
                helper, ["env", "TEST_SECRET_KEY", "PATH"], policy);

            // PATH should be present (secure baseline), secret should not leak.
            Assert.IsTrue(result.StandardOutput.Contains("PATH="));
            Assert.IsFalse(result.StandardOutput.Contains("super-secret-value-12345"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("TEST_SECRET_KEY", null);
        }
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("TEST_SECRET_KEY", null);
    }
}