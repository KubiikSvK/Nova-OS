using System.IO;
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
    }
}