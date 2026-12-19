using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace NovaOS.Skills.Tests;

[TestClass]
public class FindSkillsInstallerTests
{
    [TestMethod]
    public void InstallsFindSkillsWhenMissing()
    {
        var installer = new FindSkillsInstaller();
        var result = installer.EnsureInstalled();
        Assert.IsTrue(result.Installed, "EnsureInstalled should report Installed == true");
        Assert.IsTrue(Directory.Exists(result.SkillPath), $"Skill directory should exist at {result.SkillPath}");
    }
}
