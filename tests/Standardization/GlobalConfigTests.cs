using System.IO;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace NovaOS.Standardization.Tests;

[TestClass]
public class GlobalConfigTests
{
    private static readonly string RepoRoot =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\"));
    private static readonly string GlobalJsonPath = Path.Combine(RepoRoot, "global.json");

    [TestMethod]
    public void GlobalJsonExists()
    {
        Assert.IsTrue(File.Exists(GlobalJsonPath), $"global.json was not found at {GlobalJsonPath}.");
    }

    [TestMethod]
    public void GlobalJsonPinsSdk1000()
    {
        Assert.IsTrue(File.Exists(GlobalJsonPath), $"global.json was not found at {GlobalJsonPath}.");

        var json = File.ReadAllText(GlobalJsonPath);
        using var doc = JsonDocument.Parse(json);

        var sdk = doc.RootElement.GetProperty("sdk");
        var version = sdk.GetProperty("version").GetString();
        Assert.AreEqual("10.0.405", version);

        var rollForward = sdk.GetProperty("rollForward").GetString();
        Assert.AreEqual("latestPatch", rollForward);
    }
}
