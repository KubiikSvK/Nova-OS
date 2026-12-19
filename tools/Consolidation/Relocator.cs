using System;
using System.IO;
using System.Linq;

namespace NovaOS.Consolidation;

/// <summary>
/// Relocates an external N&Oslash;VA OS project directory tree into the authoritative root,
/// preserving source-control metadata and rewriting any project/solution references that
/// still point at the old location.
/// </summary>
public sealed class Relocator
{
    private static readonly string[] SolutionAndProjectExtensions = { ".csproj", ".sln", ".slnx" };

    /// <summary>
    /// Moves a project directory tree from <paramref name="source"/> to <paramref name="destination"/>.
    /// </summary>
    /// <param name="source">Absolute path of the source project directory.</param>
    /// <param name="destination">Absolute path of the destination project directory.</param>
    public void MoveProject(string source, string destination)
    {
        if (string.IsNullOrWhiteSpace(source))
            throw new ArgumentException("Source path must not be empty.", nameof(source));
        if (string.IsNullOrWhiteSpace(destination))
            throw new ArgumentException("Destination path must not be empty.", nameof(destination));

        var sourceDir = new DirectoryInfo(source);
        if (!sourceDir.Exists)
            throw new DirectoryNotFoundException($"Source directory not found: {source}");

        var destinationDir = new DirectoryInfo(destination);
        if (destinationDir.Exists)
            throw new IOException($"Destination directory already exists: {destination}");

        CopyDirectoryTree(sourceDir, destinationDir);
        RewritePathReferences(destinationDir, Normalize(source), Normalize(destination));

        // Clean up source directory after successful move
        sourceDir.Delete(recursive: true);
    }

    private static void CopyDirectoryTree(DirectoryInfo source, DirectoryInfo destination)
    {
        destination.Create();

        foreach (var file in source.GetFiles())
        {
            file.CopyTo(Path.Combine(destination.FullName, file.Name), overwrite: false);
        }

        foreach (var sub in source.GetDirectories())
        {
            var nextDestination = destination.CreateSubdirectory(sub.Name);
            CopyDirectoryTree(sub, nextDestination);
        }
    }

    private static void RewritePathReferences(DirectoryInfo root, string oldPath, string newPath)
    {
        foreach (var file in root.EnumerateFiles("*", SearchOption.AllDirectories))
        {
            var name = file.Name;
            var ext = Path.GetExtension(name).ToLowerInvariant();

            bool isSolutionOrProject = SolutionAndProjectExtensions.Contains(ext);
            bool isDirectoryBuildProps = string.Equals(name, "Directory.Build.props", StringComparison.OrdinalIgnoreCase);

            if (!isSolutionOrProject && !isDirectoryBuildProps)
                continue;

            var content = File.ReadAllText(file.FullName);
            var updated = content.Replace(oldPath, newPath);

            if (!string.Equals(content, updated, StringComparison.Ordinal))
            {
                File.WriteAllText(file.FullName, updated);
            }
        }
    }

    private static string Normalize(string path) => path.Replace('\\', '/');
}
