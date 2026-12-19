using System;
using System.IO;
using System.Xml.Linq;

namespace NovaOS.Standardization;

/// <summary>
/// Updates the target framework of a .csproj file to .NET 10 LTS.
/// Single-target projects are set to <c>net10.0</c>, while WinUI apps are set to
/// <c>net10.0-windows10.0.26100.0</c>. Multi-targeting (<c>TargetFrameworks</c>) is
/// collapsed to a single <c>TargetFramework</c>.
/// </summary>
public sealed class FrameworkUpdater
{
    private const string Net10 = "net10.0";
    private const string Net10Windows = "net10.0-windows10.0.26100.0";

    /// <summary>
    /// Updates <paramref name="csprojPath"/> so that its target framework targets .NET 10 LTS.
    /// </summary>
    /// <param name="csprojPath">Absolute or relative path to the .csproj file.</param>
    public void UpdateProject(string csprojPath)
    {
        if (string.IsNullOrWhiteSpace(csprojPath))
            throw new ArgumentException("Project path must not be empty.", nameof(csprojPath));

        var file = new FileInfo(csprojPath);
        if (!file.Exists)
            throw new FileNotFoundException($"Project file not found: {csprojPath}", csprojPath);

        var doc = XDocument.Load(file.FullName);
        var root = doc.Root;
        if (root == null)
            throw new InvalidDataException($"Project file is empty or malformed: {csprojPath}");

        bool isWinUI = IsWinUI(root);
        string target = isWinUI ? Net10Windows : Net10;

        var propertyGroup = root.Element("PropertyGroup");
        if (propertyGroup == null)
        {
            propertyGroup = new XElement("PropertyGroup");
            root.Add(propertyGroup);
        }

        // Collapse multi-targeting into a single target framework.
        var targetFrameworks = propertyGroup.Element("TargetFrameworks");
        if (targetFrameworks != null)
            targetFrameworks.Remove();

        var targetFramework = propertyGroup.Element("TargetFramework");
        if (targetFramework != null)
        {
            targetFramework.Value = target;
        }
        else
        {
            targetFramework = new XElement("TargetFramework", target);
            propertyGroup.Add(targetFramework);
        }

        // Annotate the migration so the change is traceable in source control.
        var existingComment = propertyGroup.Nodes()
            .OfType<XComment>()
            .FirstOrDefault(c => c.Value.Contains(".NET 10 LTS", StringComparison.OrdinalIgnoreCase));
        if (existingComment == null)
        {
            propertyGroup.AddFirst(new XComment(" Migrated to .NET 10 LTS by FrameworkUpdater. "));
        }

        doc.Save(file.FullName);
    }

    private static bool IsWinUI(XContainer root)
    {
        return root.Descendants("UseWinUI")
            .Any(e => string.Equals(e.Value, "true", StringComparison.OrdinalIgnoreCase));
    }
}
