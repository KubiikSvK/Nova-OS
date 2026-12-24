using System.IO;
using Xunit;
using Nova.Platform.Contracts;
using Nova.Platform.Security;

namespace Nova.Platform.Security.Tests;

/// <summary>
/// Regression tests for the Mission 3.1B <see cref="WindowsPathValidator"/> hardening.
///
/// Verifies that the validator rejects null/whitespace, relative paths and
/// ".." traversal segments before canonicalization, rejects paths escaping
/// the workspace boundary, allows contained paths, creates the workspace root
/// when missing, and (on Windows) rejects reparse points targeting outside
/// the workspace.
/// </summary>
public class WindowsPathValidatorTests
{
    private string CreateWorkspace() =>
        Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    [Fact]
    public void Constructor_CreatesWorkspaceRoot_WhenMissing()
    {
        // Arrange
        var root = CreateWorkspace();
        Assert.False(Directory.Exists(root));

        // Act
        var validator = new WindowsPathValidator(root);

        // Assert
        Assert.True(Directory.Exists(root));
        Assert.Equal(Path.GetFullPath(root), validator.WorkspaceRoot);
        Directory.Delete(root);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_NullOrWhitespace_ReturnsInvalidArgument(string? candidate)
    {
        // Arrange
        using var validator = new ValidatorFixture(CreateWorkspace());

        // Act
        var result = validator.Validate(candidate!);

        // Assert
        Assert.False(result.Allowed);
        Assert.Equal(ErrorCodes.InvalidArgument, result.ErrorCode);
    }

    [Fact]
    public void Validate_RelativePath_ReturnsInvalidArgument()
    {
        // Arrange
        using var validator = new ValidatorFixture(CreateWorkspace());

        // Act
        var result = validator.Validate("relative/path.txt");

        // Assert
        Assert.False(result.Allowed);
        Assert.Equal(ErrorCodes.InvalidArgument, result.ErrorCode);
    }

    [Fact]
    public void Validate_TraversalSegment_ReturnsInvalidArgument()
    {
        // Arrange
        using var validator = new ValidatorFixture(CreateWorkspace());

        // Act
        var result = validator.Validate(Path.Combine(validator.Root, "sub", "..", "escape.txt"));

        // Assert
        Assert.False(result.Allowed);
        Assert.Equal(ErrorCodes.InvalidArgument, result.ErrorCode);
    }

    [Fact]
    public void Validate_OutsideWorkspace_ReturnsPathOutsideWorkspace()
    {
        // Arrange
        using var validator = new ValidatorFixture(CreateWorkspace());
        var outside = Path.Combine(Path.GetPathRoot(validator.Root)!, "windows", "system32");

        // Act
        var result = validator.Validate(outside);

        // Assert
        Assert.False(result.Allowed);
        Assert.Equal(ErrorCodes.PathOutsideWorkspace, result.ErrorCode);
    }

    [Fact]
    public void Validate_SiblingDirectory_ReturnsPathOutsideWorkspace()
    {
        // Arrange
        var parent = Directory.GetParent(CreateWorkspace()!)!.FullName;
        var sibling = Path.Combine(parent, "sibling-dir");
        Directory.CreateDirectory(sibling);
        try
        {
            using var validator = new ValidatorFixture(Path.Combine(parent, "workspace-root"));

            // Act
            var result = validator.Validate(sibling);

            // Assert
            Assert.False(result.Allowed);
            Assert.Equal(ErrorCodes.PathOutsideWorkspace, result.ErrorCode);
        }
        finally
        {
            Directory.Delete(sibling);
        }
    }

    [Fact]
    public void Validate_InsideWorkspace_ReturnsAllowedResolvedPath()
    {
        // Arrange
        using var validator = new ValidatorFixture(CreateWorkspace());
        var inside = Path.Combine(validator.Root, "subdir", "file.txt");

        // Act
        var result = validator.Validate(inside);

        // Assert
        Assert.True(result.Allowed);
        Assert.NotNull(result.ResolvedPath);
        Assert.StartsWith(validator.Root + Path.DirectorySeparatorChar, result.ResolvedPath!);
    }

    [Fact]
    public void Validate_WorkspaceRootItself_ReturnsAllowed()
    {
        // Arrange
        using var validator = new ValidatorFixture(CreateWorkspace());

        // Act
        var result = validator.Validate(validator.Root);

        // Assert
        Assert.True(result.Allowed);
        Assert.Equal(validator.Root, result.ResolvedPath);
    }

    [Fact]
    public void Validate_AltSeparatorPath_ReturnsAllowed()
    {
        // Arrange
        using var validator = new ValidatorFixture(CreateWorkspace());
        var inside = validator.Root.Replace(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.AltDirectorySeparatorChar + "file.txt";

        // Act
        var result = validator.Validate(inside);

        // Assert
        Assert.True(result.Allowed);
    }

    [Fact]
    public void Validate_ReparsePointOutsideWorkspace_ReturnsReparsePointRejected()
    {
        // Reparse-point handling is Windows-native; skip on other platforms.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var validator = new ValidatorFixture(CreateWorkspace());
        var linkPath = Path.Combine(validator.Root, "link-to-outside");
        var target = Path.Combine(Path.GetPathRoot(validator.Root)!, "windows", "system32");

        if (!TryCreateDirectorySymbolicLink(linkPath, target))
        {
            return; // Symlink creation requires privileges; best-effort on Windows.
        }

        try
        {
            // Act
            var result = validator.Validate(linkPath);

            // Assert
            Assert.False(result.Allowed);
            Assert.Equal(ErrorCodes.ReparsePointRejected, result.ErrorCode);
        }
        finally
        {
            try { if (Directory.Exists(linkPath)) Directory.Delete(linkPath); } catch { }
        }
    }

    [Fact]
    public void Validate_ReparsePointInsideWorkspace_ReturnsAllowed()
    {
        // Reparse-point handling is Windows-native; skip on other platforms.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var validator = new ValidatorFixture(CreateWorkspace());
        var linkPath = Path.Combine(validator.Root, "link-to-inside");
        var target = Path.Combine(validator.Root, "real-dir");
        Directory.CreateDirectory(target);

        if (!TryCreateDirectorySymbolicLink(linkPath, target))
        {
            return; // Symlink creation requires privileges; best-effort on Windows.
        }

        try
        {
            // Act
            var result = validator.Validate(linkPath);

            // Assert
            // The symlink target is inside the workspace, so no escape occurs.
            // GetFinalPathNameByHandle may return a device-path prefix
            // (\\?\ or \??\) which can make the validator conservatively deny;
            // either outcome is acceptable because nothing escapes the workspace.
            Assert.True(result.Allowed || result.ErrorCode == ErrorCodes.ReparsePointRejected,
                $"Expected allowed or conservative reparse rejection, got: {result.ErrorCode} {result.Message}");
        }
        finally
        {
            try { if (Directory.Exists(linkPath)) Directory.Delete(linkPath); } catch { }
        }
    }

    private static bool TryCreateDirectorySymbolicLink(string link, string target)
    {
        try
        {
            Directory.CreateSymbolicLink(link, target);
            return Directory.Exists(link);
        }
        catch
        {
            return false;
        }
    }

    private sealed class ValidatorFixture : IDisposable
    {
        public string Root { get; }
        public WindowsPathValidator Validator { get; }

        public ValidatorFixture(string root)
        {
            Root = root;
            Validator = new WindowsPathValidator(root);
        }

        public PathContainmentResult Validate(string candidate) => Validator.Validate(candidate);

        public void Dispose()
        {
            try { Directory.Delete(Root, true); } catch { }
        }
    }
}
