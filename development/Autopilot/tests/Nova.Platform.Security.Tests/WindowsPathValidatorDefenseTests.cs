using System.IO;
using Xunit;
using Nova.Platform.Contracts;
using Nova.Platform.Security;

namespace Nova.Platform.Security.Tests
{
    /// <summary>
    /// Defense-in-depth hardening tests for <see cref="WindowsPathValidator"/>.
    ///
    /// These tests verify that the validator itself enforces invariants
    /// (explicit ".." rejection, absolute-path requirement) rather than
    /// delegating those checks to callers. This addresses the design gap
    /// identified in Mission 3.1B (Finding 4) where callers currently
    /// bear the responsibility.
    /// </summary>
    public class WindowsPathValidatorDefenseTests
    {
        private string CreateWorkspace() =>
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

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

        [Fact]
        public void Validate_TraversalSegment_ReturnsInvalidArgument_WhenValidatorOwnChecks()
        {
            // Arrange
            using var fixture = new ValidatorFixture(CreateWorkspace());

            // Act
            var result = fixture.Validate(Path.Combine(fixture.Root, "sub", "..", "escape.txt"));

            // Assert
            Assert.False(result.Allowed);
            Assert.Equal("Candidate path contains '..' traversal segments.", result.Message);
        }

        [Fact]
        public void Validate_NonAbsolutePath_ReturnsInvalidArgument_WhenValidatorOwnChecks()
        {
            // Arrange
            using var fixture = new ValidatorFixture(CreateWorkspace());
            var relativePath = Path.Combine("subdir", "file.txt");

            // Act
            var result = fixture.Validate(relativePath);

            // Assert
            Assert.False(result.Allowed);
            Assert.Equal("Candidate path must be an absolute path.", result.Message);
        }

        [Fact]
        public void Validate_AltSeparatorPath_WithNonAbsolute_ReturnsInvalidArgument()
        {
            // Arrange
            using var fixture = new ValidatorFixture(CreateWorkspace());
            // Use alt separator path that is not absolute
            var altRelPath = Path.AltDirectorySeparatorChar + "file.txt";

            // Act
            var result = fixture.Validate(altRelPath);

            // Assert
            Assert.False(result.Allowed);
            Assert.Equal("Candidate path must be an absolute path.", result.Message);
        }

        [Fact]
        public void Validate_ReparsePointOutsideWorkspace_ReturnsReparsePointRejected_WhenAvailable()
        {
            // Reparse-point handling is Windows-native; skip on other platforms.
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            // Arrange
            using var fixture = new ValidatorFixture(CreateWorkspace());
            var linkPath = Path.Combine(fixture.Root, "link-to-outside");
            var target = Path.Combine(Path.GetPathRoot(fixture.Root)!, "windows", "system32");

            if (!TryCreateDirectorySymbolicLink(linkPath, target))
            {
                return; // Symlink creation requires privileges; best-effort on Windows.
            }

            try
            {
                // Act
                var result = fixture.Validate(linkPath);

                // Assert
                Assert.False(result.Allowed);
                Assert.Contains("Reparse point targets outside workspace", result.Message);
            }
            finally
            {
                try { if (Directory.Exists(linkPath)) Directory.Delete(linkPath); } catch { }
            }
        }

        [Fact]
        public void Validate_ReparsePointInsideWorkspace_ReturnsAllowedOrConservativeRejection()
        {
            // Reparse-point handling is Windows-native; skip on other platforms.
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            // Arrange
            using var fixture = new ValidatorFixture(CreateWorkspace());
            var linkPath = Path.Combine(fixture.Root, "link-to-inside");
            var target = Path.Combine(fixture.Root, "real-dir");
            Directory.CreateDirectory(target);

            if (!TryCreateDirectorySymbolicLink(linkPath, target))
            {
                return; // Symlink creation requires privileges; best-effort on Windows.
            }

            try
            {
                // Act
                var result = fixture.Validate(linkPath);

                // Assert
                // The symlink target is inside the workspace, so no escape occurs.
                // GetFinalPathNameByHandle may return a device-path prefix
                // (\?\ or \?\?) which can make the validator conservatively deny;
                // either outcome is acceptable because nothing escapes the workspace.
                Assert.True(result.Allowed || result.ErrorCode == "ReparsePointRejected",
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
    }
}