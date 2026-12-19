using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace NovaOS.Consolidation.Tests;

[TestClass]
public class RelocatorTests
{
    [TestMethod]
    public void MovesProjectAndUpdatesSolutionReferences()
    {
        var sourceRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "source");
        var destRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "destination");

        try
        {
            Directory.CreateDirectory(Path.Combine(sourceRoot, "sub"));
            File.WriteAllText(Path.Combine(sourceRoot, "Project.csproj"),
                $"<Project><ItemGroup><ProjectReference Include=\"{sourceRoot.Replace('\\', '/')}/Other.csproj\" /></ItemGroup></Project>");
            File.WriteAllText(Path.Combine(sourceRoot, "solution.slnx"),
                $"<Solution><Project Path=\"{sourceRoot.Replace('\\', '/')}/Project.csproj\" /></Solution>");
            File.WriteAllText(Path.Combine(sourceRoot, "sub", "nested.csproj"),
                $"<Project><ItemGroup><ProjectReference Include=\"{sourceRoot.Replace('\\', '/')}/Other.csproj\" /></ItemGroup></Project>");

            var relocator = new Relocator();
            relocator.MoveProject(sourceRoot, destRoot);

            Assert.IsFalse(Directory.Exists(sourceRoot), "Source directory should no longer exist.");
            Assert.IsTrue(Directory.Exists(destRoot), "Destination directory should exist.");
            Assert.IsTrue(File.Exists(Path.Combine(destRoot, "Project.csproj")));
            Assert.IsTrue(File.Exists(Path.Combine(destRoot, "solution.slnx")));
            Assert.IsTrue(File.Exists(Path.Combine(destRoot, "sub", "nested.csproj")));

            var slnx = File.ReadAllText(Path.Combine(destRoot, "solution.slnx"));
            Assert.IsFalse(slnx.Contains(sourceRoot.Replace('\\', '/')), "Solution should not reference the old source path.");
            Assert.IsTrue(slnx.Contains(destRoot.Replace('\\', '/')), "Solution should reference the new destination path.");

            var nestedCsproj = File.ReadAllText(Path.Combine(destRoot, "sub", "nested.csproj"));
            Assert.IsFalse(nestedCsproj.Contains(sourceRoot.Replace('\\', '/')), "Nested project should not reference the old source path.");
            Assert.IsTrue(nestedCsproj.Contains(destRoot.Replace('\\', '/')), "Nested project should reference the new destination path.");
        }
        finally
        {
            if (Directory.Exists(sourceRoot)) Directory.Delete(sourceRoot, recursive: true);
            if (Directory.Exists(destRoot)) Directory.Delete(destRoot, recursive: true);
        }
    }
}
