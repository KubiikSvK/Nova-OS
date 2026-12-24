using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace NovaOS.Skills.Tests;

[TestClass]
public class FindSkillsInstallerTests
{
    /// <summary>
    /// Test double that lets each scenario inject the result of the npx run
    /// without spawning a real child process.
    /// </summary>
    private sealed class TestInstaller : FindSkillsInstaller
    {
        public Func<CancellationToken, Task<(int ExitCode, string StdOut, string StdErr, bool Cancelled)>>? RunNpxImpl { get; set; }
        public bool RunNpxCalled { get; private set; }

        public TestInstaller(string repoRoot, string skillDir, int? timeout = null)
            : base(repoRoot, skillDir, timeout) { }

        protected override async Task<(int ExitCode, string StdOut, string StdErr, bool Cancelled)> RunNpxAsync(CancellationToken cancellationToken)
        {
            RunNpxCalled = true;
            if (RunNpxImpl != null)
                return await RunNpxImpl(cancellationToken);
            return (0, string.Empty, string.Empty, false);
        }
    }

    private static (string repoRoot, string skillDir, string npxSkillDir) CreateTempLayout()
    {
        var repoRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var skillDir = Path.Combine(repoRoot, ".claude", "skills", "vercel-labs", "find-skills");
        var npxSkillDir = Path.Combine(repoRoot, ".agents", "skills", "find-skills");
        Directory.CreateDirectory(repoRoot);
        return (repoRoot, skillDir, npxSkillDir);
    }

    [TestMethod]
    public async Task InstallsFindSkillsWhenMissing()
    {
        var (repoRoot, skillDir, npxSkillDir) = CreateTempLayout();
        Directory.CreateDirectory(npxSkillDir);
        await File.WriteAllTextAsync(Path.Combine(npxSkillDir, "skill.md"), "# find-skills");

        var installer = new TestInstaller(repoRoot, skillDir)
        {
            RunNpxImpl = _ => Task.FromResult((0, "installing find-skills...", string.Empty, false))
        };

        var result = await installer.EnsureInstalledAsync();

        Assert.IsTrue(result.Installed, "EnsureInstalled should report Installed == true after a successful install");
        Assert.IsTrue(Directory.Exists(result.SkillPath), $"Skill directory should exist at {result.SkillPath}");
        Assert.AreEqual(skillDir, result.SkillPath);
        Assert.AreEqual("installing find-skills...", result.StdOut);
        Assert.AreEqual(string.Empty, result.StdErr);
        Assert.AreEqual(0, result.ExitCode);
        Assert.IsFalse(result.Cancelled);
        Assert.IsTrue(File.Exists(Path.Combine(skillDir, "skill.md")), "Skill file should be mirrored into the project-scoped directory");
    }

    [TestMethod]
    public async Task AlreadyInstalledReturnsWithoutRunningNpx()
    {
        var (repoRoot, skillDir, _) = CreateTempLayout();
        Directory.CreateDirectory(skillDir);
        await File.WriteAllTextAsync(Path.Combine(skillDir, "skill.md"), "# already there");

        var installer = new TestInstaller(repoRoot, skillDir)
        {
            RunNpxImpl = _ => throw new InvalidOperationException("RunNpxAsync must not run when the skill is already installed")
        };

        var result = await installer.EnsureInstalledAsync();

        Assert.IsTrue(result.Installed);
        Assert.AreEqual(skillDir, result.SkillPath);
        Assert.AreEqual(0, result.ExitCode);
        Assert.IsFalse(result.Cancelled);
        Assert.IsFalse(installer.RunNpxCalled, "RunNpxAsync must not be invoked when already installed");
    }

    [TestMethod]
    public async Task CancellationReturnsFailedResult()
    {
        var (repoRoot, skillDir, _) = CreateTempLayout();

        var installer = new TestInstaller(repoRoot, skillDir)
        {
            RunNpxImpl = _ => Task.FromResult((-1, string.Empty, string.Empty, true))
        };

        var result = await installer.EnsureInstalledAsync();

        Assert.IsTrue(result.Cancelled);
        Assert.IsFalse(result.Installed);
        Assert.AreEqual(-1, result.ExitCode);
    }

    [TestMethod]
    public async Task NonZeroExitCodeMeansNotInstalled()
    {
        var (repoRoot, skillDir, npxSkillDir) = CreateTempLayout();
        Directory.CreateDirectory(npxSkillDir);

        var installer = new TestInstaller(repoRoot, skillDir)
        {
            RunNpxImpl = _ => Task.FromResult((1, "npm ERR! not found", "stderr detail", false))
        };

        var result = await installer.EnsureInstalledAsync();

        Assert.IsFalse(result.Installed, "A non-zero exit code must not report the skill as installed");
        Assert.AreEqual(1, result.ExitCode);
        Assert.AreEqual("npm ERR! not found", result.StdOut);
        Assert.AreEqual("stderr detail", result.StdErr);
        Assert.IsFalse(result.Cancelled);
    }

    [TestMethod]
    public async Task EmptySourceDirectoryBlocksInstall()
    {
        var (repoRoot, skillDir, npxSkillDir) = CreateTempLayout();
        Directory.CreateDirectory(npxSkillDir);
        // Deliberately leave the npx-installed directory empty.

        var installer = new TestInstaller(repoRoot, skillDir)
        {
            RunNpxImpl = _ => Task.FromResult((0, string.Empty, string.Empty, false))
        };

        var result = await installer.EnsureInstalledAsync();

        Assert.IsFalse(result.Installed, "An empty source directory must fail the source-integrity check");
        Assert.AreEqual(0, result.ExitCode);
        Assert.IsFalse(Directory.Exists(skillDir), "No target directory should be created for an empty source");
    }

    [TestMethod]
    public async Task PathTraversalOutsideRepoRootThrows()
    {
        var (repoRoot, _, _) = CreateTempLayout();
        var skillDir = Path.GetFullPath(Path.Combine(repoRoot, "..", "..", "outside", "find-skills"));

        var installer = new TestInstaller(repoRoot, skillDir);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() => installer.EnsureInstalledAsync());
    }

    [TestMethod]
    public async Task ProcessTimeoutIsConfigurable()
    {
        var (repoRoot, skillDir, _) = CreateTempLayout();
        var installer = new TestInstaller(repoRoot, skillDir, 60_000);

        Assert.AreEqual(60_000, installer.ProcessTimeoutMilliseconds);
    }

    [TestMethod]
    public async Task StdoutAndStderrCapturedIndependently()
    {
        var (repoRoot, skillDir, npxSkillDir) = CreateTempLayout();
        Directory.CreateDirectory(npxSkillDir);
        await File.WriteAllTextAsync(Path.Combine(npxSkillDir, "skill.md"), "# x");

        var installer = new TestInstaller(repoRoot, skillDir)
        {
            RunNpxImpl = _ => Task.FromResult((0, "stdout-only", "stderr-only", false))
        };

        var result = await installer.EnsureInstalledAsync();

        Assert.AreEqual("stdout-only", result.StdOut);
        Assert.AreEqual("stderr-only", result.StdErr);
        Assert.AreEqual(0, result.ExitCode);
    }

    [TestMethod]
    public async Task AtomicPromotionCreatesTargetDirectory()
    {
        var (repoRoot, skillDir, npxSkillDir) = CreateTempLayout();
        Directory.CreateDirectory(npxSkillDir);
        await File.WriteAllTextAsync(Path.Combine(npxSkillDir, "skill.md"), "# find-skills");

        var installer = new TestInstaller(repoRoot, skillDir)
        {
            RunNpxImpl = _ => Task.FromResult((0, string.Empty, string.Empty, false))
        };

        var result = await installer.EnsureInstalledAsync();

        Assert.IsTrue(result.Installed);
        Assert.IsTrue(Directory.Exists(skillDir), "Atomic promotion should create the target skill directory");
        Assert.IsTrue(File.Exists(Path.Combine(skillDir, "skill.md")), "Skill content should be present after promotion");
    }

    [TestMethod]
    public async Task CancelledResultPreservesCapturedOutput()
    {
        var (repoRoot, skillDir, _) = CreateTempLayout();

        var installer = new TestInstaller(repoRoot, skillDir)
        {
            RunNpxImpl = _ => Task.FromResult((-1, "partial stdout", "partial stderr", true))
        };

        var result = await installer.EnsureInstalledAsync();

        Assert.IsTrue(result.Cancelled);
        Assert.IsFalse(result.Installed);
        Assert.AreEqual("partial stdout", result.StdOut);
        Assert.AreEqual("partial stderr", result.StdErr);
        Assert.AreEqual(-1, result.ExitCode);
    }

    [TestMethod]
    public async Task CancellationTokenPropagatesToInstallRun()
    {
        var (repoRoot, skillDir, _) = CreateTempLayout();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var installer = new TestInstaller(repoRoot, skillDir)
        {
            RunNpxImpl = token =>
            {
                Assert.IsTrue(token.IsCancellationRequested, "CancellationToken must be propagated into RunNpxAsync");
                return Task.FromResult((-1, string.Empty, string.Empty, true));
            }
        };

        var result = await installer.EnsureInstalledAsync(cts.Token);

        Assert.IsTrue(result.Cancelled);
        Assert.IsFalse(result.Installed);
    }
}
