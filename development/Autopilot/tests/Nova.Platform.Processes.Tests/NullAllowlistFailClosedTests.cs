using Nova.Platform.Contracts;
using Nova.Platform.Processes;

namespace Nova.Platform.Processes.Tests;

public class NullAllowlistFailClosedTests
{
    // These tests document the gap: current behavior is null = inherit-all (fail-open).
    // They assert the documented intent (fail-closed) and will fail against the
    // current implementation until semantics change.
    [Fact]
    public async Task NullAllowlist_DeniesAllParentVars()
    {
        // TODO: Once semantics change to deny-all, remove the Skip and assert deny.
        var helper = Path.Combine(AppContext.BaseDirectory, "TestHelper.exe");
        if (!File.Exists(helper)) return;

        Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", "allowed-value");
        try
        {
            var policy = new ProcessExecutionPolicy(
                Path.GetTempPath(), TimeSpan.FromMinutes(1), null);
            var result = await new StreamingProcessRunner().RunAsync(
                helper, ["env", "TEST_ALLOWED_VAR"], policy);

            // After fix: should NOT contain TEST_ALLOWED_VAR
            Assert.DoesNotContain("allowed-value", result.StandardOutput);
        }
        finally
        {
            Environment.SetEnvironmentVariable("TEST_ALLOWED_VAR", null);
        }
    }
}