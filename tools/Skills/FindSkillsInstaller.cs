using System.Diagnostics;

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
    /// Captured output from the install command (empty when already installed).
    /// </summary>
    public string Output { get; init; } = string.Empty;

    /// <summary>
    /// Exit code of the install command (0 when already installed or success).
    /// </summary>
    public int ExitCode { get; init; }
}

/// <summary>
/// Installs the Vercel Labs `find-skills` capability under the project-scoped
/// `.claude/skills/vercel-labs/find-skills` directory when it is not already present.
/// </summary>
public sealed class FindSkillsInstaller
{
    private const string SkillName = "find-skills";
    private const string SkillScope = "vercel-labs";
    // npx (extensionless) isn't resolvable by .NET's Process.Start on Windows
    // because PATHEXT doesn't include an empty extension; use npx.cmd directly.
    private const string NpxCmd = "npx.cmd";
    private const string InstallArguments = "skills add vercel-labs/skills --skill find-skills";
    private const int ProcessTimeoutMilliseconds = 180_000;

    private readonly string _repoRoot;
    private readonly string _skillDir;

    /// <summary>
    /// Initializes a new instance of the <see cref="FindSkillsInstaller"/> class.
    /// </summary>
    public FindSkillsInstaller()
    {
        _repoRoot = FindRepoRoot();
        _skillDir = Path.Combine(_repoRoot, ".claude", "skills", SkillScope, SkillName);
    }

    /// <summary>
    /// Ensures the find-skills skill is installed under the project-scoped
    /// `.claude/skills/vercel-labs/find-skills` directory.
    /// </summary>
    /// <returns>A <see cref="FindSkillsInstallResult"/> describing the outcome.</returns>
    public FindSkillsInstallResult EnsureInstalled()
    {
        // Step 1: Check whether the spec'd skill directory exists.
        if (Directory.Exists(_skillDir))
        {
            return new FindSkillsInstallResult
            {
                Installed = true,
                SkillPath = _skillDir,
                Output = $"Skill '{SkillName}' already installed at {_skillDir}",
                ExitCode = 0
            };
        }

        // Step 2: If absent, run `npx skills add vercel-labs/skills --skill find-skills`
        var (exitCode, output) = RunNpx();

        // Step 3: npx installs to `.agents/skills/find-skills`. Mirror the installed
        // skill into the project-scoped location required by the task spec.
        var nxpSkillDir = Path.Combine(_repoRoot, ".agents", "skills", SkillName);
        if (exitCode == 0 && Directory.Exists(nxpSkillDir))
        {
            MirrorSkill(nxpSkillDir, _skillDir);
        }

        // Step 4: Confirm the skill directory now exists.
        var installed = Directory.Exists(_skillDir);

        return new FindSkillsInstallResult
        {
            Installed = installed,
            SkillPath = _skillDir,
            Output = output,
            ExitCode = exitCode
        };
    }

    /// <summary>
    /// Runs `npx.cmd skills add vercel-labs/skills --skill find-skills` and captures output.
    /// </summary>
    private (int ExitCode, string Output) RunNpx()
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

        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();

        var exited = process.WaitForExit(ProcessTimeoutMilliseconds);
        if (!exited)
        {
            try { process.Kill(); } catch { }
            return (-1, output + error);
        }

        return (process.ExitCode, output + error);
    }

    /// <summary>
    /// Mirrors a skill directory tree from source to target, overwriting existing files.
    /// </summary>
    private static void MirrorSkill(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        foreach (var file in Directory.GetFiles(sourceDir))
        {
            var fileName = Path.GetFileName(file);
            File.Copy(file, Path.Combine(targetDir, fileName), overwrite: true);
        }
        foreach (var subDir in Directory.GetDirectories(sourceDir))
        {
            var dirName = Path.GetFileName(subDir);
            MirrorSkill(subDir, Path.Combine(targetDir, dirName));
        }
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
