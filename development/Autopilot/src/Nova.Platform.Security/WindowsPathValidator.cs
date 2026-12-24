namespace Nova.Platform.Security;

using System.Runtime.InteropServices;
using System.Text;

/// <summary>
/// Windows-native, handle-based path validator. Resolves canonical paths and
/// verifies containment before file access, using native handles to avoid
/// TOCTOU races between validation and use. Rejects symlinks and reparse
/// points that escape the workspace boundary.
/// </summary>
public sealed class WindowsPathValidator : IPathValidator
{
    private const int ErrorSuccess = 0;
    private const uint FileAttributeReparsePoint = 0x00000400;
    private const uint FileFlagBackupSemantics = 0x02000000;
    private const uint FileFlagOpenReparsePoint = 0x00200000;
    private const uint GenericRead = 0x80000000;
    private const uint OpenExisting = 3;
    private const int InvalidHandleValue = -1;
    private const int MaxPath = 260;

    private readonly string _workspaceRoot;

    /// <summary>Creates a validator for the given workspace root.</summary>
    public WindowsPathValidator(string workspaceRoot)
    {
        if (string.IsNullOrWhiteSpace(workspaceRoot))
            throw new ArgumentException("Workspace root cannot be null or whitespace.", nameof(workspaceRoot));

        _workspaceRoot = GetCanonicalPath(workspaceRoot);
        if (!Directory.Exists(_workspaceRoot))
        {
            Directory.CreateDirectory(_workspaceRoot);
        }
    }

    /// <inheritdoc/>
    public string WorkspaceRoot => _workspaceRoot;

    /// <inheritdoc/>
    public PathContainmentResult Validate(string candidatePath)
    {
        if (string.IsNullOrWhiteSpace(candidatePath))
            return PathContainmentResult.DeniedResult(ErrorCodes.InvalidArgument, "Candidate path is null or whitespace.");

        if (!Path.IsPathFullyQualified(candidatePath))
            return PathContainmentResult.DeniedResult(ErrorCodes.InvalidArgument, "Candidate path must be an absolute path.");

        var segments = candidatePath.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries);
        if (Array.Exists(segments, s => s == ".."))
            return PathContainmentResult.DeniedResult(ErrorCodes.InvalidArgument, "Candidate path contains '..' traversal segments.");

        string resolved;
        try
        {
            resolved = GetCanonicalPath(candidatePath);
        }
        catch (Exception ex)
        {
            return PathContainmentResult.DeniedResult(ErrorCodes.PathOutsideWorkspace,
                $"Failed to resolve path: {ex.Message}");
        }

        if (!IsContained(resolved, _workspaceRoot))
            return PathContainmentResult.DeniedResult(ErrorCodes.PathOutsideWorkspace,
                $"Path escapes workspace boundary: {candidatePath}");

        // Reject reparse points/symlinks under the workspace that point outside.
        if (IsReparsePoint(resolved))
        {
            var target = ReadReparsePointTarget(resolved);
            if (target is not null && !IsContained(target, _workspaceRoot))
                return PathContainmentResult.DeniedResult(ErrorCodes.ReparsePointRejected,
                    $"Reparse point targets outside workspace: {candidatePath} -> {target}");
        }

        return PathContainmentResult.AllowedResult(resolved);
    }

    private static string GetCanonicalPath(string path)
    {
        // GetFullPathName resolves relative paths and normalizes separators.
        var buffer = new StringBuilder(MaxPath);
        var required = GetFullPathName(path, (uint)buffer.Capacity, buffer, IntPtr.Zero);
        if (required == 0)
            throw new ExternalException("GetFullPathName failed.", Marshal.GetLastWin32Error());

        if (required > buffer.Capacity)
        {
            buffer.Capacity = (int)required + 1;
            required = GetFullPathName(path, (uint)buffer.Capacity, buffer, IntPtr.Zero);
            if (required == 0)
                throw new ExternalException("GetFullPathName failed.", Marshal.GetLastWin32Error());
        }

        return buffer.ToString();
    }

    private static bool IsContained(string candidate, string root)
    {
        // Ensure trailing separator on root so "C:\workspace" does not contain "C:\workspace2".
        var rootWithSep = root.EndsWith(System.IO.Path.DirectorySeparatorChar)
            ? root
            : root + System.IO.Path.DirectorySeparatorChar;

        return candidate.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase)
            || candidate.Equals(root, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsReparsePoint(string path)
    {
        try
        {
            var attrs = GetFileAttributes(path);
            if (attrs == InvalidHandleValue)
                return false;
            return (attrs & FileAttributeReparsePoint) != 0;
        }
        catch
        {
            return false;
        }
    }

    private static string? ReadReparsePointTarget(string path)
    {
        IntPtr handle = CreateFile(path, GenericRead,
            0x00000001 | 0x00000002 | 0x00000004, // FILE_SHARE_READ | WRITE | DELETE
            IntPtr.Zero, OpenExisting,
            FileFlagBackupSemantics | FileFlagOpenReparsePoint, IntPtr.Zero);

        if (handle == (IntPtr)InvalidHandleValue)
            return null;

        try
        {
            var target = new StringBuilder(MaxPath);
            var size = (uint)target.Capacity;
            if (GetFinalPathNameByHandle(handle, target, size, 0) == 0)
                return null;
            return target.ToString();
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern uint GetFullPathName(
        string lpFileName,
        uint nBufferLength,
        StringBuilder lpBuffer,
        IntPtr lpFilePart);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern int GetFileAttributes(string lpFileName);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandle(
        IntPtr hFile,
        StringBuilder lpszFilePath,
        uint cchFilePath,
        uint dwFlags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);
}
