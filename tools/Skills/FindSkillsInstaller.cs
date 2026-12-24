using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace NovaOS.Skills;

/// <summary>
/// Result of an <see cref="FindSkillsInstaller"/> installation run.
/// </summary>
public sealed class FindSkillsInstallResult
{
    /// <summary>
    /// Whether the find-skills skill is installed after the run.
    /// </summary>
    public bool Installed { get; init; }

    /// <summary>
    /// Full path to the installed skill directory.
    /// </summary>
    public string SkillPath { get; init; } = string.Empty;

    /// <summary>
    /// Captured stdout from the install command (empty when already installed).
    /// </summary>
    public string StdOut { get; init; } = string.Empty;

    /// <summary>
    /// Captured stderr from the install command (empty when already installed).
    /// </summary>
    public string StdErr { get; init; } = string.Empty;

    /// <summary>
    /// Exit code of the install command (0 when already installed or success).
    /// </summary>
    public int ExitCode { get; init; }

    /// <summary>
    /// Whether the operation was cancelled before completion.
    /// </summary>
    public bool Cancelled { get; init; }
}

/// <summary>
/// Installs the Vercel Labs `find-skills` capability under the project-scoped
/// `.claude/skills/vercel-labs/find-skills` directory when it is not already present.
/// </summary>
public class FindSkillsInstaller
{
    private const string SkillName = "find-skills";
    private const string SkillScope = "vercel-labs";
    // npx (extensionless) isn't resolvable by .NET's Process.Start on Windows
    // because PATHEXT doesn't include an empty extension; use npx.cmd directly.
    private const string NpxCmd = "npx.cmd";
    private const string InstallArguments = "skills add vercel-labs/skills --skill find-skills";
    private const int DefaultProcessTimeoutMilliseconds = 180_000;

    private readonly string _repoRoot;
    private readonly string _skillDir;
    private readonly int _processTimeoutMilliseconds;

    /// <summary>
    /// Initializes a new instance using the repository root discovered from the
    /// current directory and the project-scoped skill directory.
    /// </summary>
    /// <param name="processTimeoutMilliseconds">Optional timeout for the npx process. Defaults to 180000 ms (3 minutes).</param>
    public FindSkillsInstaller(int? processTimeoutMilliseconds = null)
    {
        var root = FindRepoRoot();
        _repoRoot = root;
        _skillDir = Path.Combine(root, ".claude", "skills", SkillScope, SkillName);
        _processTimeoutMilliseconds = processTimeoutMilliseconds ?? DefaultProcessTimeoutMilliseconds;
        ProcessTimeoutMilliseconds = _processTimeoutMilliseconds;
    }

    /// <summary>
    /// Initializes a new instance with an explicit repository root and skill directory.
    /// </summary>
    /// <param name="repoRoot">Repository root path.</param>
    /// <param name="skillDir">Target skill directory path.</param>
    /// <param name="processTimeoutMilliseconds">Optional timeout for the npx process.</param>
    public FindSkillsInstaller(string repoRoot, string skillDir, int? processTimeoutMilliseconds = null)
    {
        _repoRoot = Path.GetFullPath(repoRoot);
        _skillDir = Path.GetFullPath(skillDir);
        _processTimeoutMilliseconds = processTimeoutMilliseconds ?? DefaultProcessTimeoutMilliseconds;
        ProcessTimeoutMilliseconds = _processTimeoutMilliseconds;
    }

    /// <summary>
    /// The configured process timeout in milliseconds.
    /// </summary>
    public int ProcessTimeoutMilliseconds { get; }

    /// <summary>
    /// Ensures the find-skills skill is installed under the project-scoped
    /// `.claude/skills/vercel-labs/find-skills` directory.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation. Cancellation terminates any
    /// in-flight child process and returns a failed result rather than throwing.</param>
    /// <returns>A <see cref="FindSkillsInstallResult"/> describing the outcome.</returns>
    public async Task<FindSkillsInstallResult> EnsureInstalledAsync(CancellationToken cancellationToken = default)
    {
        ValidateSkillPathContained(_skillDir);

        if (Directory.Exists(_skillDir))
        {
            return new FindSkillsInstallResult
            {
                Installed = true,
                SkillPath = _skillDir,
                StdOut = $"Skill '{SkillName}' already installed at {_skillDir}",
                ExitCode = 0,
                Cancelled = false
            };
        }

        var (exitCode, stdOut, stdErr, cancelled) = await RunNpxAsync(cancellationToken).ConfigureAwait(false);

        if (cancelled)
        {
            return new FindSkillsInstallResult
            {
                Installed = false,
                SkillPath = _skillDir,
                StdOut = stdOut,
                StdErr = stdErr,
                ExitCode = exitCode,
                Cancelled = true
            };
        }

        var npxSkillDir = Path.Combine(_repoRoot, ".agents", "skills", SkillName);
        var installSucceeded = false;

        if (exitCode == 0 && Directory.Exists(npxSkillDir))
        {
            installSucceeded = TryInstallWithAtomicPromotion(npxSkillDir, _skillDir);
        }

        var installed = Directory.Exists(_skillDir) && installSucceeded;

        return new FindSkillsInstallResult
        {
            Installed = installed,
            SkillPath = _skillDir,
            StdOut = stdOut,
            StdErr = stdErr,
            ExitCode = exitCode,
            Cancelled = cancelled
        };
    }

    /// <summary>
    /// Synchronous wrapper around <see cref="EnsureInstalledAsync"/>.
    /// </summary>
    public FindSkillsInstallResult EnsureInstalled(CancellationToken cancellationToken = default)
    {
        return EnsureInstalledAsync(cancellationToken).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Runs `npx.cmd skills add vercel-labs/skills --skill find-skills` and captures
    /// stdout/stderr independently. Virtual so tests can substitute a fake runner.
    /// </summary>
    protected virtual async Task<(int ExitCode, string StdOut, string StdErr, bool Cancelled)> RunNpxAsync(CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = NpxCmd,
            Arguments = InstallArguments,
            WorkingDirectory = _repoRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(startInfo)!;
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            new CancellationTokenSource(_processTimeoutMilliseconds).Token);

        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        using (linkedCts.Token.Register(state =>
        {
            var proc = (Process)state!;
            try { if (!proc.HasExited) proc.Kill(); } catch { }
        }, process))
        {
            try
            {
                await process.WaitForExitAsync(linkedCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                try { if (!process.HasExited) process.Kill(); } catch { }
                await Task.WhenAll(stdoutTask, stderrTask);
                return (-1, await stdoutTask, await stderrTask, true);
            }
        }

        var exitCode = process.ExitCode;
        var stdOut = await stdoutTask;
        var stdErr = await stderrTask;
        return (exitCode, stdOut, stdErr, false);
    }

    /// <summary>
    /// Installs a skill from source to target using a temp directory and atomic promotion.
    /// Validates source integrity (no empty sources, no reparse points/symlinks, all paths
    /// contained within the source) before installing. Never overwrites an existing target
    /// without first promoting through a temp directory.
    /// </summary>
    private static bool TryInstallWithAtomicPromotion(string sourceDir, string targetDir)
    {
        if (!Directory.Exists(sourceDir))
            return false;

        var sourceFiles = Directory.GetFiles(sourceDir, "*.*", SearchOption.AllDirectories);
        if (sourceFiles.Length == 0)
            return false;

        var sourceRoot = Path.GetFullPath(sourceDir);
        foreach (var file in sourceFiles)
        {
            try
            {
                var attrs = File.GetAttributes(file);
                if ((attrs & FileAttributes.ReparsePoint) != 0)
                    return false;

                var resolved = Path.GetFullPath(file);
                if (!IsPathContained(resolved, sourceRoot))
                    return false;
            }
            catch
            {
                return false;
            }
        }

        var targetParent = Path.GetDirectoryName(targetDir);
        if (string.IsNullOrEmpty(targetParent))
            return false;

        Directory.CreateDirectory(targetParent);

        var tempDir = Path.Combine(targetParent, $".tmp-{Guid.NewGuid():N}");
        try
        {
            CopyDirectoryTree(sourceDir, tempDir);
            if (Directory.Exists(targetDir))
            {
                Directory.Delete(targetDir, recursive: true);
            }
            Directory.Move(tempDir, targetDir);
            return true;
        }
        catch
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
            throw;
        }
    }

    private static void CopyDirectoryTree(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        foreach (var file in Directory.GetFiles(sourceDir))
        {
            var destFile = Path.Combine(targetDir, Path.GetFileName(file));
            if (File.Exists(destFile))
                continue;
            File.Copy(file, destFile, overwrite: false);
        }
        foreach (var subDir in Directory.GetDirectories(sourceDir))
        {
            CopyDirectoryTree(subDir, Path.Combine(targetDir, Path.GetFileName(subDir)));
        }
    }

    private void ValidateSkillPathContained(string candidatePath)
    {
        var repoRoot = Path.GetFullPath(_repoRoot);
        var candidate = Path.GetFullPath(candidatePath);
        if (!IsPathContained(candidate, repoRoot))
        {
            throw new ArgumentException(
                $"Skill path '{candidatePath}' is not contained within repository root '{repoRoot}'.",
                nameof(candidatePath));
        }
    }

    private static bool IsPathContained(string candidate, string root)
    {
        var normalizedRoot = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        return candidate.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRepoRoot()
    {
        var current = Directory.GetCurrentDirectory();
        while (!string.IsNullOrEmpty(current))
        {
            if (File.Exists(Path.Combine(current, "NovaOS.slnx")))
            {
                return current;
            }
            var parent = Directory.GetParent(current);
            if (parent == null)
                break;
            current = parent.FullName;
        }
        return Directory.GetCurrentDirectory();
    }
}
