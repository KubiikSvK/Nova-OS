# Root Consolidation, .NET 10 Standardization, and Find-Skills Integration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Consolidate all NØVA OS‑related content under the authoritative root, migrate every project to .NET 10 LTS, and integrate the Vercel Labs `find‑skills` capability with a controlled skill‑discovery workflow.

**Architecture:** The ecosystem consists of multiple applications (Builder, Welcome, Control Center), shared libraries, development Autopilot, and documentation. We will keep each application as a separate project within a unified solution, update all project files to target .NET 10, and add a global `global.json` and `Directory.Packages.props` for SDK and package version centralization. Skill discovery will be encapsulated in a `Skills` service library and an inventory document.

**Tech Stack:** .NET 10 LTS, Windows App SDK 2.7.2, WinUI 3, CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection, NuGet, Vercel Labs `skills` CLI.

**Spec:** `Documentation/ROOT_CONSOLIDATION_SPEC.md` (the spec you provided in the prompt).

## Global Constraints

- All source must reside under `C:\Users\jvane\Projekty\NOVA-OS`.
- `main` branch is read‑only; all work occurs on the `work` branch.
- Target framework for every project: `net10.0-windows10.0.26100.0` (or `net10.0` for non‑UI libraries).
- No preview SDKs or mixed .NET versions.
- No hard‑coded user‑facing strings; use `ILocalizationService`.
- Preserve all uncommitted changes and Git history.
- All skill installations must be approved by the user before execution.

## Review Focus

- Missing or broken project references after relocation.
- Incompatible NuGet packages that require .NET 11 or later.
- Localization resources that reference moved paths.
- Skill installation scripts that could execute untrusted code.
- Git worktree or branch inconsistencies that could lose user work.

---

### Task 1: Inventory Existing NØVA OS Content Outside Authoritative Root

**Files:**
- Create: `tools/Consolidation/Inventory.cs`
- Modify: `README.md` (add inventory summary section)
- Test: `tests/Consolidation/InventoryTests.cs`

**Interfaces:**
- Consumes: None (stand‑alone script).
- Produces: `List<string> ExternalPaths` – absolute paths of all NØVA OS‑related directories/files outside the root.

- [ ] **Step 1: Write the failing test**

```csharp
[Fact]
public void DetectsExternalPaths()
{
    var inventory = new Inventory();
    var paths = inventory.GetExternalPaths();
    Assert.Contains("C:/Users/jvane/SomeOtherFolder/Builder", paths);
}
```

- [ ] **Step 2: Run test to verify it fails**

```bash
dotnet test tests/Consolidation/InventoryTests.cs::DetectsExternalPaths -v
```

- [ ] **Step 3: Implement `Inventory.GetExternalPaths()`**

Create a console utility that walks the user profile, searches for directories named `Builder`, `Welcome`, `ControlCenter`, `Autopilot`, `Shared*` etc., and returns those not under the authoritative root.

- [ ] **Step 4: Run test to verify it passes**

- [ ] **Step 5: Commit**

```bash
git add tools/Consolidation/Inventory.cs tests/Consolidation/InventoryTests.cs README.md
git commit -m "add inventory tool for external NØVA OS content"
```

---

### Task 2: Backup External Content Prior to Move

**Files:**
- Create: `tools/Consolidation/Backup.cs`
- Modify: `README.md` (add backup instructions)
- Test: `tests/Consolidation/BackupTests.cs`

**Interfaces:**
- Consumes: `List<string> ExternalPaths` from Task 1.
- Produces: `string BackupArchivePath` – path to a zip archive containing the backed‑up content.

- [ ] **Step 1: Write the failing test**

```csharp
[Fact]
public void CreatesBackupArchive()
{
    var backup = new Backup();
    var archive = backup.CreateBackup(new[] { "C:/Temp/Builder" });
    Assert.True(File.Exists(archive));
    Assert.EndsWith(".zip", archive);
}
```

- [ ] **Step 2: Run test to verify it fails**

- [ ] **Step 3: Implement `Backup.CreateBackup(IEnumerable<string>)`**

Use `System.IO.Compression.ZipFile` to zip each supplied directory into a timestamped archive stored under `C:/Users/jvane/Projekty/NOVA-OS/backup/`.

- [ ] **Step 4: Run test to verify it passes**

- [ ] **Step 5: Commit**

```bash
git add tools/Consolidation/Backup.cs tests/Consolidation/BackupTests.cs README.md
git commit -m "add backup utility for safe relocation"
```

---

### Task 3: Relocate External Projects Into Authoritative Root

**Files:**
- Create: `tools/Consolidation/Relocator.cs`
- Modify: Solution files (`NovaOS.slnx`, `NovaOS.Builder/NovaOS.Builder.sln`) to reference new locations.
- Test: `tests/Consolidation/RelocatorTests.cs`

**Interfaces:**
- Consumes: `List<string> ExternalPaths` (Task 1) and `string BackupArchivePath` (Task 2).
- Produces: Updated solution files that compile.

- [ ] **Step 1: Write the failing test**

```csharp
[Fact]
public void MovesProjectAndUpdatesSolution()
{
    var reloc = new Relocator();
    reloc.MoveProject("C:/Temp/Builder", "C:/Users/jvane/Projekty/NOVA-OS/Builder");
    var sln = File.ReadAllText("C:/Users/jvane/Projekty/NOVA-OS/NovaOS.slnx");
    Assert.Contains("Builder/NovaOS.Builder.csproj", sln);
}
```

- [ ] **Step 2: Run test to verify it fails**

- [ ] **Step 3: Implement `Relocator.MoveProject(source, destination)`**

Copy the directory tree, preserve `.git` metadata (if present), then update any `.csproj`, `.sln`, `.slnx`, and `Directory.Build.props` entries that reference the old path.

- [ ] **Step 4: Run test to verify it passes**

- [ ] **Step 5: Commit**

```bash
git add Builder/NovaOS.Builder.csproj NovaOS.slnx
git commit -m "relocate Builder project into authoritative root and update solution"
```

---

### Task 4: Standardize .NET Target Framework to .NET 10 LTS

**Files:**
- Create: `tools/Standardization/FrameworkUpdater.cs`
- Modify: Every `.csproj` under the root.
- Test: `tests/Standardization/FrameworkUpdaterTests.cs`

**Interfaces:**
- Consumes: None (reads project files from disk).
- Produces: Updated `.csproj` files targeting `net10.0-windows10.0.26100.0` for UI apps and `net10.0` for libraries.

- [ ] **Step 1: Write the failing test**

```csharp
[Fact]
public void UpdatesTargetFramework()
{
    var updater = new FrameworkUpdater();
    updater.UpdateProject("Builder/NovaOS.Builder.csproj");
    var doc = XDocument.Load("Builder/NovaOS.Builder.csproj");
    var tf = doc.Root.Element("PropertyGroup").Element("TargetFramework").Value;
    Assert.Equal("net10.0-windows10.0.26100.0", tf);
}
```

- [ ] **Step 2: Run test to verify it fails**

- [ ] **Step 3: Implement `FrameworkUpdater.UpdateProject(string csprojPath)`**

Parse the XML, replace `<TargetFramework>` values, add a comment noting the migration, and ensure any `<TargetFrameworks>` nodes are split into single values.

- [ ] **Step 4: Run test to verify it passes**

- [ ] **Step 5: Commit**

```bash
git add Builder/NovaOS.Builder.csproj
git commit -m "standardize Builder project to .NET 10 LTS"
```

Repeat the same steps for each project (Welcome, ControlCenter, Autopilot, Shared services, test projects). Create a parameterized test that enumerates all `.csproj` files.

---

### Task 5: Add Global `global.json` and `Directory.Packages.props`

**Files:**
- Create: `global.json`
- Create: `Directory.Packages.props`
- Modify: `README.md` to document SDK version.
- Test: `tests/Standardization/GlobalConfigTests.cs`

**Interfaces:**
- Consumes: None.
- Produces: Central SDK version lock and package version centralization.

- [ ] **Step 1: Write the failing test**

```csharp
[Fact]
public void GlobalJsonExistsAndPinsSdk()
{
    Assert.True(File.Exists("global.json"));
    var json = JObject.Parse(File.ReadAllText("global.json"));
    Assert.Equal("10.0.0", (string)json["sdk"]["version"]);
}
```

- [ ] **Step 2: Run test to verify it fails**

- [ ] **Step 3: Implement `global.json` and `Directory.Packages.props`**

`global.json` should contain:
```json
{ "sdk": { "version": "10.0.0", "rollForward": "latestPatch" } }
```
`Directory.Packages.props` should list common package versions (e.g., CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection) with `<PackageVersion>` elements.

- [ ] **Step 4: Run test to verify it passes**

- [ ] **Step 5: Commit**

```bash
git add global.json Directory.Packages.props
git commit -m "add SDK lock and central package version file"
```

---

### Task 6: Verify Build and Test Across the Consolidated Ecosystem

**Files:**
- Create: `tools/Verification/BuildVerifier.cs`
- Test: `tests/Verification/BuildVerifierTests.cs`

**Interfaces:**
- Consumes: None (executes `dotnet build` and `dotnet test`).
- Produces: Build and test exit codes, log files under `artifacts/build/`.

- [ ] **Step 1: Write the failing test**

```csharp
[Fact]
public void BuildSucceeds()
{
    var verifier = new BuildVerifier();
    var result = verifier.RunBuild();
    Assert.Equal(0, result.ExitCode);
}
```

- [ ] **Step 2: Run test to verify it fails**

- [ ] **Step 3: Implement `BuildVerifier.RunBuild()`**

Invoke `dotnet build` for the solution and capture output; similarly run `dotnet test`. Store logs.

- [ ] **Step 4: Run test to verify it passes**

- [ ] **Step 5: Commit**

```bash
git add tools/Verification/BuildVerifier.cs tests/Verification/BuildVerifierTests.cs
git commit -m "add build and test verification utility"
```

---

### Task 7: Install `find‑skills` Capability (If Not Present)

**Files:**
- Create: `tools/Skills/FindSkillsInstaller.cs`
- Modify: `.claude/skills/` folder to include the skill.
- Test: `tests/Skills/FindSkillsInstallerTests.cs`

**Interfaces:**
- Consumes: None.
- Produces: Skill installed under `C:/Users/jvane/Projekty/NOVA-OS/.claude/skills/vercel-labs/find-skills`.

- [ ] **Step 1: Write the failing test**

```csharp
[Fact]
public void InstallsFindSkillsWhenMissing()
{
    var installer = new FindSkillsInstaller();
    var result = installer.EnsureInstalled();
    Assert.True(result.Installed);
    Assert.True(Directory.Exists(".claude/skills/vercel-labs/find-skills"));
}
```

- [ ] **Step 2: Run test to verify it fails**

- [ ] **Step 3: Implement `FindSkillsInstaller.EnsureInstalled()`**

Check for the skill directory; if absent, run the CLI command:
```bash
npx skills add vercel-labs/skills --skill find-skills
```
Capture output, verify success, and place the skill under the project‑scoped `.claude/skills` directory.

- [ ] **Step 4: Run test to verify it passes**

- [ ] **Step 5: Commit**

```bash
git add .claude/skills/vercel-labs/find-skills
git commit -m "install find-skills capability"
```

---

### Task 8: Create Skill Inventory Document

**Files:**
- Create: `Documentation/SkillInventory.md`
- Modify: `README.md` (link to inventory).
- Test: None (documentation only).

**Interfaces:**
- Consumes: List of installed skills (output from `find‑skills` and existing `.claude/skills`).
- Produces: Markdown table with columns: Skill Name, Source Repo, Version/Commit, Scope, Purpose, Security Review Status, Approval.

- [ ] **Step 1: Write the failing test** (optional – we will treat as manual verification; skip test step).

- [ ] **Step 2: Implement `SkillInventoryGenerator`**

Scan `.claude/skills` directory, run `find‑skills` to discover external candidates, and write the markdown file.

- [ ] **Step 3: Run the generator locally and verify content**

- [ ] **Step 4: Commit**

```bash
git add Documentation/SkillInventory.md README.md
git commit -m "add skill inventory document"
```

---

### Task 9: Document Development Autopilot Skill‑Aware Orchestration

**Files:**
- Create: `Documentation/AutopilotSkillWorkflow.md`
- Modify: `Autopilot/SkillWorkflow.cs` (placeholder implementation).

**Interfaces:**
- Consumes: Skill inventory (Task 8).
- Produces: Design document describing discovery, evaluation, approval, and usage workflow.

- [ ] **Step 1: Write the document** (manual authoring – no test required).

- [ ] **Step 2: Add placeholder code to illustrate workflow integration**

- [ ] **Step 3: Commit**

```bash
git add Documentation/AutopilotSkillWorkflow.md Autopilot/SkillWorkflow.cs
git commit -m "document skill‑aware Autopilot workflow"
```

---

### Task 10: Final Verification and Reporting

**Files:**
- Create: `docs/superpowers/reports/2026-12-19-consolidation-report.md`
- Modify: `README.md` (add link to final report).

**Interfaces:**
- Consumes: All artifacts produced by previous tasks.
- Produces: Comprehensive report matching the "Final Report" section of the original specification.

- [ ] **Step 1: Assemble report** – copy data from backup logs, build logs, skill inventory, and migration summaries.

- [ ] **Step 2: Verify that no NØVA OS content remains outside the root** (run the inventory tool from Task 1 and assert empty list).

- [ ] **Step 3: Commit**

```bash
git add docs/superpowers/reports/2026-12-19-consolidation-report.md README.md
git commit -m "add final consolidation and standardization report"
```

---

## Execution Handoff

Plan complete and saved to `docs/superpowers/plans/2026-12-19-root-consolidation.md`. Please review the plan. Which execution approach would you prefer?

- **Subagent-driven** – a fresh subagent implements each task and a fresh reviewer checks it before the next one starts, then a whole‑branch review at the end. Most thorough; costs a fresh context per task and per review.
- **Native** – I implement every task myself in this session, then run a single reviewer on the final branch. Cheapest and fastest; no independent review until the end.

I recommend **Subagent‑driven** because the work touches many independent subsystems (project relocation, framework migration, skill installation) and each step introduces breaking‑change risks that benefit from isolated verification.

Does the plan capture what you want, and which approach should we use?