using System;
using System.IO;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace NovaOS.Standardization.Tests;

[TestClass]
public class FrameworkUpdaterTests
{
    [TestMethod]
    public void UpdatesSingleTargetFrameworkToNet10()
    {
        var csproj = WriteProject("net11.0", isWinUI: false);

        var updater = new FrameworkUpdater();
        updater.UpdateProject(csproj);

        var doc = XDocument.Load(csproj);
        var tf = doc.Root!.Element("PropertyGroup")!.Element("TargetFramework")!.Value;
        Assert.AreEqual("net10.0", tf);
    }

    [TestMethod]
    public void UpdatesWinUISingleTargetFrameworkToNet10Windows()
    {
        var csproj = WriteProject("net11.0", isWinUI: true);

        var updater = new FrameworkUpdater();
        updater.UpdateProject(csproj);

        var doc = XDocument.Load(csproj);
        var tf = doc.Root!.Element("PropertyGroup")!.Element("TargetFramework")!.Value;
        Assert.AreEqual("net10.0-windows10.0.26100.0", tf);
    }

    [TestMethod]
    public void CollapsesMultiTargetingToSingleNet10()
    {
        var csproj = WriteProject("net11.0;net8.0;net9.0", isWinUI: false, multiTarget: true);

        var updater = new FrameworkUpdater();
        updater.UpdateProject(csproj);

        var doc = XDocument.Load(csproj);
        var pg = doc.Root!.Element("PropertyGroup")!;
        Assert.IsNull(pg.Element("TargetFrameworks"), "TargetFrameworks should be removed.");
        Assert.AreEqual("net10.0", pg.Element("TargetFramework")!.Value);
    }

    [TestMethod]
    public void CollapsesMultiTargetingToSingleNet10WindowsForWinUI()
    {
        var csproj = WriteProject("net11.0;net8.0", isWinUI: true, multiTarget: true);

        var updater = new FrameworkUpdater();
        updater.UpdateProject(csproj);

        var doc = XDocument.Load(csproj);
        var pg = doc.Root!.Element("PropertyGroup")!;
        Assert.IsNull(pg.Element("TargetFrameworks"), "TargetFrameworks should be removed.");
        Assert.AreEqual("net10.0-windows10.0.26100.0", pg.Element("TargetFramework")!.Value);
    }

    [TestMethod]
    public void ThrowsWhenFileDoesNotExist()
    {
        var updater = new FrameworkUpdater();
        Assert.ThrowsException<FileNotFoundException>(() => updater.UpdateProject(@"C:\does\not\exist.csproj"));
    }

    [TestMethod]
    public void ThrowsWhenPathIsEmpty()
    {
        var updater = new FrameworkUpdater();
        Assert.ThrowsException<ArgumentException>(() => updater.UpdateProject(string.Empty));
    }

    private static string WriteProject(string target, bool isWinUI, bool multiTarget = false)
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "Project.csproj");

        string tfElement = multiTarget
            ? $"<TargetFrameworks>{target}</TargetFrameworks>"
            : $"<TargetFramework>{target}</TargetFramework>";

        string winUI = isWinUI ? "<UseWinUI>true</UseWinUI>" : string.Empty;

        File.WriteAllText(path, $@"<Project Sdk=""Microsoft.NET.Sdk"">
  <PropertyGroup>
    {tfElement}
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    {winUI}
  </PropertyGroup>
</Project>");
        return path;
    }
}
