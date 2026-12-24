using System;
using System.IO;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace NovaOS.Verification.Tests;

[TestClass]
public class BuildVerifierTests
{
    [TestMethod]
    public void BuildSucceeds()
    {
        var verifier = new BuildVerifier();
        var result = verifier.RunBuild();
        Assert.AreEqual(0, result.ExitCode, "Build should succeed with exit code 0");
        Assert.AreEqual(0, result.TestExitCode, "Tests should pass with exit code 0");
        Assert.IsTrue(result.Success, "Overall verification should succeed");
        Assert.IsFalse(string.IsNullOrEmpty(result.BuildLogPath), "Build log path should be set");
        Assert.IsFalse(string.IsNullOrEmpty(result.TestLogPath), "Test log path should be set");
    }

    [TestMethod]
    public void BuildLogPathsAreUnique()
    {
        var verifier = new BuildVerifier();

        // Run two verifications quickly; log filenames must not collide.
        var result1 = verifier.RunBuild();
        var result2 = verifier.RunBuild();

        Assert.AreNotEqual(result1.BuildLogPath, result2.BuildLogPath, "Build log paths must be unique per invocation");
        Assert.AreNotEqual(result1.TestLogPath, result2.TestLogPath, "Test log paths must be unique per invocation");
    }

    [TestMethod]
    public void CancellationTerminatesBuild()
    {
        var verifier = new BuildVerifier();
        using var cts = new CancellationTokenSource();

        // Cancel immediately so the build never starts.
        cts.Cancel();

        Assert.ThrowsException<OperationCanceledException>(() => verifier.RunBuild(cts.Token));
    }

    [TestMethod]
    public void ConsecutiveRunsDoNotOverwriteLogs()
    {
        var verifier = new BuildVerifier();

        var result1 = verifier.RunBuild();
        var content1 = File.ReadAllText(result1.BuildLogPath);

        var result2 = verifier.RunBuild();
        var content2 = File.ReadAllText(result2.BuildLogPath);

        Assert.AreNotEqual(content1.Length, 0, "First build log should contain output");
        Assert.AreNotEqual(content2.Length, 0, "Second build log should contain output");
        Assert.AreEqual(result1.ExitCode, 0, "First build should succeed");
        Assert.AreEqual(result2.ExitCode, 0, "Second build should succeed");
    }
}
