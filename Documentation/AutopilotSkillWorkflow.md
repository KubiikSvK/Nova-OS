# Skill-Aware Autopilot Orchestration

## Overview

This document describes the workflow for discovering, evaluating, approving, and using skills within the NØVA OS Builder development environment. It integrates with the `find-skills` capability from Vercel Labs to provide a controlled skill-discovery mechanism.

## Discovery

Skills are discovered using the `find-skills` capability installed from vercel-labs/skills. The `find-skills` CLI command queries the Vercel Labs skills repository and returns available skills with metadata including source repo, version/commit, and description.

### Commands

```bash
# List all discoverable skills
find-skills list

# Search for a specific skill
find-skills search <query>
```

## Evaluation

Each discovered skill is evaluated against the following criteria:

| Criterion | Question |
|-----------|----------|
| **Relevance** | Does the skill address a genuine need in the NØVA OS Builder workflow? |
| **Safety** | Does the skill execute trusted code only? No arbitrary code execution. |
| **Maintainability** | Is the skill well-documented and under active maintenance? |
| **Compatibility** | Does the skill integrate with the .NET 10 / Windows App SDK stack? |

## Approval

All skill installations must be explicitly approved by the user. The approval process:

1. Review the skill's source repo and metadata
2. Verify the skill's purpose aligns with project goals
3. Confirm no security risks (no untrusted code execution)
4. Record the approval in the Skill Inventory

### Approved Skills

| Skill Name | Source | Purpose | Approval Status |
|-----------|--------|---------|----------------|
| find-skills | vercel-labs/skills | Skill discovery and installation | user-approved (2026-12-19) |
| async-concurrency | internal | .NET async/concurrency design | pre-approved |
| csharp-best-practices | internal | C# idiomatic coding | pre-approved |
| ... | ... | ... | ... |

## Usage Workflow

### 1. Discover

Run `find-skills list` or `find-skills search <term>` to find relevant skills.

### 2. Evaluate

Review the skill's metadata, source repo, and purpose against the evaluation criteria.

### 3. Approve

If the skill passes evaluation, the user explicitly approves installation. The skill is then installed via the `EnsureInstalled()` method of the `FindSkillsInstaller` service.

### 4. Integrate

Installed skills are available under `.claude/skills/`. Each skill's `SKILL.md` documents its interface and usage.

### 5. Uninstall (if needed)

Run `find-skills uninstall <skill-name>` to remove a previously installed skill. Verify removal in the Skill Inventory.

## Integration with FindSkillsInstaller

The `FindSkillsInstaller.EnsureInstalled()` method:

1. Checks if the skill directory exists under `.claude/skills/vercel-labs/find-skills`
2. If absent, runs `npx skills add vercel-labs/skills --skill find-skills`
3. Mirrors the installed skill from `.agents/skills/find-skills` to `.claude/skills/vercel-labs/find-skills`
4. Returns `FindSkillsInstallResult` with `Installed`, `SkillPath`, `Output`, and `ExitCode`

## Example: Using a Discovered Skill

```csharp
// Discover and ensure a skill is installed
var installer = new FindSkillsInstaller();
var result = installer.EnsureInstalled();

if (result.Installed && Directory.Exists(result.SkillPath))
{
    // Skill is available - read its SKILL.md for interface
    var skillMd = File.ReadAllText(Path.Combine(result.SkillPath, "SKILL.md"));
    // Parse and use the skill's commands/functions
}
```

---

*Document generated 2026-12-19 as part of the Root Consolidation, .NET 10 Standardization & Find-Skills Integration Implementation Plan.*