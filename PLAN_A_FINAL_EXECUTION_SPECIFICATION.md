# NØVA Ecosystem — Plan A Final Execution Specification

**Date:** 2026-12-18  
**Repository root:** `C:\Users\jvane\Projekty\NOVA-OS`  
**Authorization scope:** READ ONLY. Do not execute the migration. Do not modify any files. Do not run git mutations. This document is a specification only.

---

## 1. Final Architecture and Ownership

### 1.1 Fixed architectural decisions (from approved plan)

| Decision | Rationale |
|---|---|
| NØVA Platform Layer is an independent architectural pillar | Shared foundation, owned by no product |
| Physical root is `Platform/` at repository root | Independent from both products |
| NØVA OS and NØVA Development Autopilot are independent products | Neither references the other |
| Both products may reference Platform | Platform is a downstream dependency of both |
| Platform must never reference either product | No upward dependency, acyclic graph |
| NØVA OS must never depend on Autopilot | Product independence |
| `NovaOS.slnx` remains the canonical NØVA OS solution | Existing, builds cleanly, unchanged |
| Root `NOVA-Development-Autopilot.slnx` becomes the canonical Autopilot solution | Currently empty; will be populated with Autopilot projects |
| `Platform/Nova.Platform.slnx` becomes the canonical Platform solution | New; registers all Platform projects and tests |
| Platform libraries use `net10.0` | Common TFM, cross-referenceable by both products |
| `Nova.Autopilot.Storage` remains Autopilot-owned | Not promoted to Platform |
| Storage references `Nova.Platform.Contracts` directly through ProjectReference | Direct dependency, no abstraction layer |
| Remove the unused Processes → Security ProjectReference | Declared but unused in source code |
| Processes retains references to Contracts and Diagnostics | Both are actually used in Processes source |
| Do not introduce unnecessary abstractions or duplicate contracts | Minimal, clean dependency graph |
| Plan A and Plan B remain completely separate approvals | Structural migration ≠ feature implementation |

### 1.2 Product ownership matrix

| Product | Owns | Canonical solution |
|---|---|---|
| NØVA OS | NovaOS.Shared.Contracts, NovaOS.Builder, NovaOS.Welcome, NovaOS.ControlCenter | `NovaOS.slnx` (repo root) |
| NØVA Development Autopilot | Nova.Autopilot.Storage, Nova.Autopilot.Storage.Tests | `NOVA-Development-Autopilot.slnx` (repo root) |
| NØVA Platform Layer | Nova.Platform.Contracts, Diagnostics, Security, Processes + their tests | `Platform/Nova.Platform.slnx` (new) |

### 1.3 Cross-product dependency rule

```
NØVA OS products → Platform ✓ (allowed)
Autopilot → Platform ✓ (allowed, via Storage → Contracts)
Platform → NØVA OS ✗ (forbidden)
Platform → Autopilot ✗ (forbidden)
NØVA OS → Autopilot ✗ (forbidden)
Autopilot → NØVA OS ✗ (forbidden)
```

---

## 2. Exact Target Directory Structure

All paths are relative to repository root `C:\Users\jvane\Projekty\NOVA-OS`.

```
Repository root (C:\Users\jvane\Projekty\NOVA-OS)
├── NovaOS.slnx                              [CANONICAL NØVA OS SOLUTION — unchanged]
├── NOVA-Development-Autopilot.slnx          [CANONICAL AUTOPILOT SOLUTION — to be populated]
├── Platform/                                [NEW — independent Platform root]
│   ├── Nova.Platform.slnx                   [NEW — canonical Platform solution]
│   ├── src/
│   │   ├── Nova.Platform.Contracts/
│   │   │   ├── Nova.Platform.Contracts.csproj   [moved from NOVA-Development-Autopilot/src/Nova.Platform.Contracts/]
│   │   │   └── (source files unchanged)
│   │   ├── Nova.Platform.Diagnostics/
│   │   │   ├── Nova.Platform.Diagnostics.csproj [moved]
│   │   │   └── (source files unchanged)
│   │   ├── Nova.Platform.Security/
│   │   │   ├── Nova.Platform.Security.csproj [moved]
│   │   │   └── (source files unchanged)
│   │   └── Nova.Platform.Processes/
│   │       ├── Nova.Platform.Processes.csproj [moved — Security reference removed]
│   │       └── (source files unchanged)
│   └── tests/
│       ├── Nova.Platform.Processes.Tests/
│       │   ├── Nova.Platform.Processes.Tests.csproj [moved]
│       │   └── (source files unchanged — UnitTest1.cs placeholder)
│       └── Nova.Platform.Security.Tests/
│           ├── Nova.Platform.Security.Tests.csproj [moved]
│           └── (source files unchanged — UnitTest1.cs placeholder)
├── NovaOS/                                  [existing — unchanged]
│   ├── NovaOS.Shared.Contracts/
│   ├── NovaOS.Builder/
│   │   └── NovaOS.Builder.slnx
│   ├── NovaOS.Welcome/
│   │   └── NovaOS.Welcome.slnx
│   └── NovaOS.ControlCenter/
│       └── NovaOS.ControlCenter.slnx
└── NOVA-Development-Autopilot/              [existing — Autopilot-owned]
    ├── src/
    │   └── Nova.Autopilot.Storage/          [stays — not moved]
    │       └── Nova.Autopilot.Storage.csproj [Contracts reference path updated]
    └── tests/
        └── Nova.Autopilot.Storage.Tests/     [stays — not moved]
            └── Nova.Autopilot.Storage.Tests.csproj [Contracts reference path updated]
```

### 2.1 Files NOT moved (explicitly preserved)

- `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/` — Autopilot-owned, stays in place
- `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/` — Autopilot-owned, stays in place
- `NovaOS/` directory tree — NØVA OS products, untouched
- `NOVA_Autopilot_Documentation/` — untracked, preserved
- `.claude/` — untracked, preserved
- `NOVA-Development-Autopilot.slnx` — stays at repo root, gets populated
- `NovaOS.slnx` — stays at repo root, unchanged

---

## 3. Canonical Solution Contents

### 3.1 NovaOS.slnx (NØVA OS — canonical, unchanged)

Preserve exactly its existing four projects:

| Project | Path | Deploy platform |
|---|---|---|
| NovaOS.Shared.Contracts | `NovaOS.Shared.Contracts/NovaOS.Shared.Contracts.csproj` | Any CPU |
| NovaOS.Builder | `NovaOS.Builder/NovaOS.Builder.csproj` | x64 |
| NovaOS.Welcome | `NovaOS.Welcome/NovaOS.Welcome.csproj` | x64 |
| NovaOS.ControlCenter | `NovaOS.ControlCenter/NovaOS.ControlCenter.csproj` | x64 |

**No changes** to this solution file.

### 3.2 NOVA-Development-Autopilot.slnx (Autopilot — canonical, currently empty)

Register the following projects:

| Project | Path |
|---|---|
| Nova.Autopilot.Storage | `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/Nova.Autopilot.Storage.csproj` |
| Nova.Autopilot.Storage.Tests | `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj` |

Do **not** register NØVA OS product projects.

> **Question:** Should Platform projects also be registered here since Storage references Contracts? The approved decision says Storage references Platform.Contracts directly through ProjectReference. If Contracts moves to `Platform/`, the relative path from `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/` to `Platform/src/Nova.Platform.Contracts/` would be `..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj`. The Autopilot solution does not need to register Platform projects to build Storage — MSBuild resolves ProjectReferences by file path, not by solution registration. However, registering them could be convenient. **Decision pending user approval.**

### 3.3 Platform/Nova.Platform.slnx (Platform — canonical, new)

Register the following projects:

| Project | Path |
|---|---|
| Nova.Platform.Contracts | `Platform/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj` |
| Nova.Platform.Diagnostics | `Platform/src/Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj` |
| Nova.Platform.Security | `Platform/src/Nova.Platform.Security/Nova.Platform.Security.csproj` |
| Nova.Platform.Processes | `Platform/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` |
| Nova.Platform.Processes.Tests | `Platform/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` |
| Nova.Platform.Security.Tests | `Platform/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` |

Do **not** include Autopilot Storage or NØVA OS projects.

### 3.4 Multi-solution project registration analysis

**Question:** Does registering a project in multiple `.slnx` files create any build or ownership issue?

**Answer:** No. A `.slnx` file is a solution-level container that lists projects for IDE grouping and build orchestration. Registering the same project GUID/path in multiple solution files is supported by MSBuild and Visual Studio. Each solution builds independently; there is no coupling between solutions through project registration. The only shared artifact is the `.csproj` file itself, which lives in one physical location. Building `NovaOS.slnx` does not touch `Platform/Nova.Platform.slnx` projects unless a ProjectReference path crosses between them (which it does not — NØVA OS does not reference Platform in this plan).

**Ownership:** Each solution "owns" the projects it registers for build/orchestration purposes, but physical file ownership is determined by directory location, not solution registration. A project can be registered in multiple solutions without changing its physical location or build behavior.

---

## 4. Exact ProjectReference Mapping

### 4.1 Current → target ProjectReference state

| Project file | Current ProjectReferences | Target ProjectReferences | Change |
|---|---|---|---|
| `Platform/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj` | None | None | None |
| `Platform/src/Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Path unchanged (sibling structure preserved under `src/`) |
| `Platform/src/Nova.Platform.Security/Nova.Platform.Security.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Path unchanged |
| `Platform/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` + `..\Nova.Platform.Diagnostics\Nova.Platform.Diagnostics.csproj` + `..\Nova.Platform.Security\Nova.Platform.Security.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` + `..\Nova.Platform.Diagnostics\Nova.Platform.Diagnostics.csproj` | **Security reference removed** |
| `Platform/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` | None | `..\..\src\Nova.Platform.Processes\Nova.Platform.Processes.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | **Added** (currently placeholder, no references) |
| `Platform/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` | `..\..\src\Nova.Platform.Security\Nova.Platform.Security.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Same paths (unchanged) | Path unchanged (sibling structure preserved under `tests/`) |
| `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/Nova.Autopilot.Storage.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | `..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | **Path updated** (Contracts moves to Platform/) |
| `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj` | `..\..\src\Nova.Autopilot.Storage\Nova.Autopilot.Storage.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | `..\..\src\Nova.Autopilot.Storage\Nova.Autopilot.Storage.csproj` + `..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | **Contracts path updated** |

### 4.2 Relative path derivation (after migration)

From `Platform/src/Nova.Platform.Diagnostics/` → `Platform/src/Nova.Platform.Contracts/`: `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` (unchanged, siblings under `src/`)

From `Platform/tests/Nova.Platform.Processes.Tests/` → `Platform/src/Nova.Platform.Processes/`: `..\..\src\Nova.Platform.Processes\Nova.Platform.Processes.csproj`

From `Platform/tests/Nova.Platform.Processes.Tests/` → `Platform/src/Nova.Platform.Contracts/`: `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj`

From `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/` → `Platform/src/Nova.Platform.Contracts/`: `..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj`

From `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/` → `Platform/src/Nova.Platform.Contracts/`: `..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj`

---

## 5. File-by-File Migration Manifest

### 5.1 Files to be moved (source → destination)

| # | Source path | Destination path | Type | Notes |
|---|---|---|---|---|
| 1 | `NOVA-Development-Autopilot/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj` | `Platform/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj` | Project file | net11.0 → net10.0 (TFM change, documented, requires approval G3) |
| 2 | `NOVA-Development-Autopilot/src/Nova.Platform.Contracts/ErrorCodes.cs` | `Platform/src/Nova.Platform.Contracts/ErrorCodes.cs` | Source | Unchanged |
| 3 | `NOVA-Development-Autopilot/src/Nova.Platform.Contracts/Enums.cs` | `Platform/src/Nova.Platform.Contracts/Enums.cs` | Source | Unchanged |
| 4 | `NOVA-Development-Autopilot/src/Nova.Platform.Contracts/CorrelationId.cs` | `Platform/src/Nova.Platform.Contracts/CorrelationId.cs` | Source | Unchanged |
| 5 | `NOVA-Development-Autopilot/src/Nova.Platform.Contracts/Result.cs` | `Platform/src/Nova.Platform.Contracts/Result.cs` | Source | Unchanged |
| 6 | `NOVA-Development-Autopilot/src/Nova.Platform.Contracts/Class1.cs` | `Platform/src/Nova.Platform.Contracts/Class1.cs` | Source | Unchanged |
| 7 | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj` | `Platform/src/Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj` | Project file | net11.0 → net10.0 |
| 8 | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/ILogger.cs` | `Platform/src/Nova.Platform.Diagnostics/ILogger.cs` | Source | Unchanged |
| 9 | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/LogEvent.cs` | `Platform/src/Nova.Platform.Diagnostics/LogEvent.cs` | Source | Unchanged |
| 10 | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/LoggerOptions.cs` | `Platform/src/Nova.Platform.Diagnostics/LoggerOptions.cs` | Source | Unchanged |
| 11 | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/Redactor.cs` | `Platform/src/Nova.Platform.Diagnostics/Redactor.cs` | Source | Unchanged |
| 12 | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/InMemoryLogger.cs` | `Platform/src/Nova.Platform.Diagnostics/InMemoryLogger.cs` | Source | Unchanged |
| 13 | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/HealthCheck.cs` | `Platform/src/Nova.Platform.Diagnostics/HealthCheck.cs` | Source | Unchanged |
| 14 | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/Usings.cs` | `Platform/src/Nova.Platform.Diagnostics/Usings.cs` | Source | Unchanged |
| 15 | `NOVA-Development-Autopilot/src/Nova.Platform.Security/Nova.Platform.Security.csproj` | `Platform/src/Nova.Platform.Security/Nova.Platform.Security.csproj` | Project file | net11.0 → net10.0 |
| 16 | `NOVA-Development-Autopilot/src/Nova.Platform.Security/WindowsPathValidator.cs` | `Platform/src/Nova.Platform.Security/WindowsPathValidator.cs` | Source | Unchanged |
| 17 | `NOVA-Development-Autopilot/src/Nova.Platform.Security/Contracts.cs` | `Platform/src/Nova.Platform.Security/Contracts.cs` | Source | Unchanged |
| 18 | `NOVA-Development-Autopilot/src/Nova.Platform.Security/Usings.cs` | `Platform/src/Nova.Platform.Security/Usings.cs` | Source | Unchanged |
| 19 | `NOVA-Development-Autopilot/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` | `Platform/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` | Project file | net11.0 → net10.0; Security ProjectReference removed |
| 20 | `NOVA-Development-Autopilot/src/Nova.Platform.Processes/ISafeProcessRunner.cs` | `Platform/src/Nova.Platform.Processes/ISafeProcessRunner.cs` | Source | Unchanged |
| 21 | `NOVA-Development-Autopilot/src/Nova.Platform.Processes/SafeProcessRunner.cs` | `Platform/src/Nova.Platform.Processes/SafeProcessRunner.cs` | Source | Unchanged |
| 22 | `NOVA-Development-Autopilot/src/Nova.Platform.Processes/ProcessResult.cs` | `Platform/src/Nova.Platform.Processes/ProcessResult.cs` | Source | Unchanged |
| 23 | `NOVA-Development-Autopilot/src/Nova.Platform.Processes/Usings.cs` | `Platform/src/Nova.Platform.Processes/Usings.cs` | Source | Unchanged |
| 24 | `NOVA-Development-Autopilot/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` | `Platform/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` | Project file | net11.0 → net10.0; project references added |
| 25 | `NOVA-Development-Autopilot/tests/Nova.Platform.Processes.Tests/UnitTest1.cs` | `Platform/tests/Nova.Platform.Processes.Tests/UnitTest1.cs` | Source | Unchanged (placeholder) |
| 26 | `NOVA-Development-Autopilot/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` | `Platform/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` | Project file | net11.0 → net10.0 |
| 27 | `NOVA-Development-Autopilot/tests/Nova.Platform.Security.Tests/UnitTest1.cs` | `Platform/tests/Nova.Platform.Security.Tests/UnitTest1.cs` | Source | Unchanged (placeholder) |

### 5.2 Files to be modified (in place)

| # | File | Modification | Reason |
|---|---|---|---|
| M1 | `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/Nova.Autopilot.Storage.csproj` | Update Contracts ProjectReference path from `..\Nova.Platform.Contracts\...` to `..\..\Platform\src\Nova.Platform.Contracts\...` | Contracts moves to Platform/ |
| M2 | `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj` | Update Contracts ProjectReference path from `..\..\src\Nova.Platform.Contracts\...` to `..\..\Platform\src\Nova.Platform.Contracts\...` | Contracts moves to Platform/ |
| M3 | `NOVA-Development-Autopilot.slnx` | Register Nova.Autopilot.Storage and Nova.Autopilot.Storage.Tests projects | Populate empty canonical Autopilot solution |
| M4 | `Platform/Nova.Platform.slnx` | **Create new** with all 6 Platform project entries | New canonical Platform solution |

### 5.3 Files NOT touched

- `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/Contracts.cs` — source unchanged
- `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/Records.cs` — source unchanged
- `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/MigrationRunner.cs` — source unchanged
- `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/SqliteStorage.cs` — source unchanged
- `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/Usings.cs` — source unchanged
- `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/SqliteStorageTests.cs` — source unchanged
- `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/Usings.cs` — source unchanged
- All `NovaOS/` project files and source — untouched
- All `NovaOS/` per-project `.slnx` files — untouched
- `NovaOS.slnx` — untouched
- `NOVA_Autopilot_Documentation/` — untracked, preserved
- `.claude/` — untracked, preserved
- `Documentation/Technical/VISION_BASELINE.md` — immutable baseline, untouched
- `NovaOS.Builder/Documentation/Vision/` — protected path, never touched

---

## 6. Backup and Integrity Strategy

### 6.1 Pre-migration capture (read-only)

1. **File inventory:** Enumerate every file listed in Section 5.1 and 5.2. Record full path, size, and last-modified timestamp.
2. **SHA-256 hashes:** Compute SHA-256 hash of every file in Sections 5.1 and 5.2. Store in a secure location outside the repository (e.g., external drive or user-designated backup location).
3. **Baseline git state:** Record `git status --short`, `git branch -a`, `git worktree list`, `git stash list` output.
4. **Baseline build results:** Record `dotnet build NovaOS.slnx` result (0 errors, 0 warnings, ~14s — already verified).

### 6.2 Backup requirement

Back up every file that will be modified (M1–M4) and every file that will be moved (1–27) to a location **outside the repository**. Backups must be complete byte-for-byte copies.

### 6.3 Integrity verification points

| Checkpoint | Method | Pass criterion |
|---|---|---|
| Pre-migration hash | SHA-256 of all 27 source files + 4 modified files | Recorded before any change |
| Post-move hash | SHA-256 of all 27 moved files at destination | All hashes match pre-migration exactly |
| Modified file diff | Compare M1–M4 against backups | Only intended changes present |
| Untracked file preservation | `git status --short` vs baseline | Only original untracked items present |
| Build integrity | `dotnet build Platform/Nova.Platform.slnx` | 0 errors, 0 warnings |
| Build integrity | `dotnet build NOVA-Development-Autopilot.slnx` | 0 errors, 0 warnings |
| Build integrity | `dotnet build NovaOS.slnx` | 0 errors, 0 warnings |
| Test integrity | `dotnet test Platform/Nova.Platform.slnx` | Existing tests pass |
| Test integrity | `dotnet test NOVA-Development-Autopilot.slnx` | Existing Storage tests pass |

### 6.4 Mandatory rules (from approved plan)

- Record a complete file inventory before migration.
- Record SHA-256 hashes.
- Back up every file that will be modified.
- Store backups outside the repository.
- Never overwrite a file whose current content differs from the expected migration state.
- Never delete a directory unless every file inside it is verified as migration-created.
- Stop rollback if unexpected user modifications or files are detected.
- Never use destructive Git commands (`git clean`, `git reset`, `git checkout`, `git restore`, `git revert`, broad staging).
- Preserve all existing untracked and modified files.
- Do not assume the repository is clean.

---

## 7. Rollback Decision Tree

```
START: Migration execution begins

├─ Step 1: Capture pre-migration inventory + SHA-256 hashes + backups
│          ↓ (all captured successfully)
├─ Step 2: Create Platform/ directory structure
│          ↓
├─ Step 3: Move 27 source files (1–27 in manifest)
│          ↓
├─ Step 4: Update ProjectReferences in moved csproj files (paths only)
│          ↓
├─ Step 5: Remove Processes → Security ProjectReference
│          ↓
├─ Step 6: Update M1, M2 (Storage → Contracts paths)
│          ↓
├─ Step 7: Populate NOVA-Development-Autopilot.slnx (M3)
│          ↓
├─ Step 8: Create Platform/Nova.Platform.slnx (M4)
│          ↓
└─ Step 9: Verify (build Platform solution, build Autopilot solution,
           build NovaOS.slnx, run existing tests, verify SHA-256 hashes)

          ↓
   ┌──────┴──────┐
   │  ALL PASS   │  ANY FAIL
   └──────┬──────┘
          ↓
   AWAIT USER APPROVAL   →   ROLLBACK TRIGGERED
   (Plan B separate)         ↓
                              │
                    ┌─────────┴─────────┐
                    │ Check for unexpected│
                    │ user modifications │
                    └─────────┬─────────┘
                              ↓
                    ┌─────────┴─────────┐
                    │ Unexpected changes │
                    │ detected?          │
                    └─────────┬─────────┘
              YES ┌───────────┴───────────┐ NO
                  ↓                       ↓
          HALT ROLLBACK         Proceed with rollback:
          Alert user.         R1–R8 below.
          Do not proceed.

ROLLBACK STEPS (never destructive git):

R1. Compare current git status against baseline captured pre-migration.
    If unexpected modified/untracked files exist beyond original baseline
    (.claude/, NOVA-Development-Autopilot.slnx, NOVA_Autopilot_Documentation/,
    working tree root), STOP and alert user.

R2. Restore all 27 moved Platform source files from backups to original
    locations under NOVA-Development-Autopilot/src/Nova.Platform.*/ and
    NOVA-Development-Autopilot/tests/Nova.Platform.*.Tests/.

R3. Restore M1 (Nova.Autopilot.Storage.csproj) from backup.

R4. Restore M2 (Nova.Autopilot.Storage.Tests.csproj) from backup.

R5. Restore M3 (NOVA-Development-Autopilot.slnx) from backup (empty state).

R6. Delete Platform/Nova.Platform.slnx ONLY if it was created by this
    migration and contains only migration-created entries.

R7. Delete Platform/ directory ONLY if every file inside it is verified
    as migration-created. Never delete the entire Platform directory blindly.
    Never delete or overwrite files not explicitly created by the migration.

R8. Verify original repository state:
    - git status --short matches baseline (only original untracked items).
    - No new modifications beyond original untracked items.
    - Rebuild NovaOS.slnx — confirm 0 errors, 0 warnings.
    - Verify SHA-256 hashes of restored files match pre-migration backups.

ROLLBACK COMPLETE → Await further user instructions.
```

---

## 8. Git/Worktree Execution Strategy

### 8.1 Current repository state (read-only, verified)

| Item | Value |
|---|---|
| Current branch | `main` (only local branch) |
| Remote branches | `origin/HEAD -> origin/main`, `origin/main` |
| Worktrees | One main worktree at repo root (commit 67548e9) |
| Stashes | None |
| Untracked items | `.claude/`, `NOVA-Development-Autopilot.slnx`, `NOVA-Development-Autopilot/`, `NOVA_Autopilot_Documentation/` |
| `worktree-enable-windows-targeting` branch | Does NOT exist locally or remotely |

### 8.2 Why migration must not run on `main`

`main` is the production baseline. The migration involves:
- Moving 27 files
- Modifying 4 files in place
- Creating a new `Platform/` directory and `Platform/Nova.Platform.slnx`
- Populating the previously-empty `NOVA-Development-Autopilot.slnx`

If any step fails mid-way, `main` would be left in an inconsistent partially-migrated state with no clean way to revert without destructive git commands (which are forbidden). Running on `main` risks corrupting the only canonical branch.

### 8.3 Recommended branch name

`platform-migration-plan-a` — descriptive, clearly tied to Plan A structural migration.

### 8.4 Recommended worktree location

A worktree at `C:\Users\jvane\Projekty\NOVA-OS-Platform-Migration` (sibling to the main repo, not nested inside it), or a worktree directory inside the repo such as `.wt/platform-migration`. **Location pending user approval.**

### 8.5 Required preconditions

1. User explicit approval to create branch `platform-migration-plan-a` (or alternative name).
2. User explicit approval to create a worktree at the proposed location.
3. User confirmation that existing untracked files (`.claude/`, `NOVA-Development-Autopilot.slnx`, `NOVA_Autopilot_Documentation/`) will be preserved and carried into the worktree.
4. Pre-migration inventory, SHA-256 hashes, and backups completed and stored outside the repository.
5. All verification checkpoints (Section 6) pass on the migration branch/worktree.

### 8.6 Required user approvals (Git/worktree)

| Approval | Action |
|---|---|
| GA1 | Create branch `platform-migration-plan-a` from `main` |
| GA2 | Create worktree at approved location |
| GA3 | Confirm untracked files preservation strategy |
| GA4 | Confirm pre-migration inventory/hashes/backups are complete |
| GA5 | Authorize migration execution on the branch/worktree (not on main) |
| GA6 | Authorize merge of migration results back to `main` (separate, post-verification) |

### 8.7 Safe handling of existing untracked files

- `.claude/` — carry into worktree, do not modify
- `NOVA-Development-Autopilot.slnx` — this is the canonical Autopilot solution; it will be populated by the migration. It exists at repo root as untracked. In the worktree, it will be tracked as part of the migration branch.
- `NOVA-Development-Autopilot/` — carries into worktree; this is where Platform source currently lives before the move.
- `NOVA_Autopilot_Documentation/` — carry into worktree, do not modify

### 8.8 Execution constraints (no git mutations)

- Do not create branches or worktrees without explicit user approval (GA1, GA2).
- Do not stage, commit, merge, or push anything.
- Do not use `git clean`, `git reset`, `git checkout`, `git restore`, `git revert`.
- Do not use broad staging commands (`git add -A`).
- All git operations are read-only until explicitly authorized.

---

## 9. Build and Test Verification Commands

All commands are read-only verification (do not modify project files or packages). Run from repository root.

### 9.1 Platform solution build

```powershell
dotnet build "Platform/Nova.Platform.slnx"
```

**Expected result:** SUCCESS, 0 errors, 0 warnings. All 6 projects build:
- Nova.Platform.Contracts
- Nova.Platform.Diagnostics
- Nova.Platform.Security
- Nova.Platform.Processes
- Nova.Platform.Processes.Tests
- Nova.Platform.Security.Tests

### 9.2 Autopilot solution build

```powershell
dotnet build "NOVA-Development-Autopilot.slnx"
```

**Expected result:** SUCCESS, 0 errors, 0 warnings. Both projects build:
- Nova.Autopilot.Storage
- Nova.Autopilot.Storage.Tests

### 9.3 NØVA OS solution build

```powershell
dotnet build "NovaOS.slnx"
```

**Expected result:** SUCCESS, 0 errors, 0 warnings, ~14s. All 4 projects build:
- NovaOS.Shared.Contracts
- NovaOS.Builder
- NovaOS.Welcome
- NovaOS.ControlCenter

### 9.4 Existing Storage tests

```powershell
dotnet test "NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj"
```

**Expected result:** 12 tests pass (the existing SqliteStorageTests facts).

### 9.5 Existing Platform tests

```powershell
dotnet test "Platform/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj"
dotnet test "Platform/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj"
```

**Expected result:** Placeholder UnitTest1.cs tests run (1 test each, trivially passing). No real test coverage yet — Plan B will add real tests.

### 9.6 Project-reference integrity

Verify that every ProjectReference path in every migrated/modified `.csproj` resolves to an existing file:

```powershell
# Pseudocode — verify each path exists
Test-Path "Platform/src/Nova.Platform.Diagnostics/../Nova.Platform.Contracts/Nova.Platform.Contracts.csproj"
Test-Path "Platform/src/Nova.Platform.Security/../Nova.Platform.Contracts/Nova.Platform.Contracts.csproj"
Test-Path "Platform/src/Nova.Platform.Processes/../Nova.Platform.Contracts/Nova.Platform.Contracts.csproj"
Test-Path "Platform/src/Nova.Platform.Processes/../Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj"
Test-Path "Platform/tests/Nova.Platform.Processes.Tests/../../src/Nova.Platform.Processes/Nova.Platform.Processes.csproj"
Test-Path "Platform/tests/Nova.Platform.Processes.Tests/../../src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj"
Test-Path "Platform/tests/Nova.Platform.Security.Tests/../../src/Nova.Platform.Security/Nova.Platform.Security.csproj"
Test-Path "Platform/tests/Nova.Platform.Security.Tests/../../src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj"
Test-Path "NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/../../Platform/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj"
Test-Path "NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/../../Platform/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj"
```

**Expected result:** All paths resolve to existing files.

### 9.7 File inventory and SHA-256 verification

```powershell
# Pre-migration: capture
Get-ChildItem -Recurse <each source path> | Get-FileHash -Algorithm SHA256 > pre-migration-hashes.txt

# Post-migration: verify
Get-FileHash -Algorithm SHA256 <each destination path>  # Compare against pre-migration-hashes.txt
```

**Expected result:** Every post-migration hash matches its pre-migration hash exactly.

### 9.8 Untracked file preservation

```powershell
git status --short
```

**Expected result:** Only the original untracked items appear:
```
?? .claude/
?? NOVA-Development-Autopilot.slnx
?? NOVA-Development-Autopilot/
?? NOVA_Autopilot_Documentation/
```
No additional unexpected modified or untracked files.

---

## 10. Remaining Risks and Approval Gates

### 10.1 Risks

| # | Risk | Severity | Status |
|---|---|---|---|
| R1 | TFM mismatch: Platform at net11.0 vs proposed net10.0; NØVA OS products at net10.0-windows... may not reference net11.0 Platform libraries | High | Documented, requires G3 |
| R2 | Empty `NOVA-Development-Autopilot.slnx` cannot build until populated | Medium | Requires GA5/M3 |
| R3 | `Nova.Autopilot.Storage` (net10.0) references `Nova.Platform.Contracts`; if Contracts moves to `Platform/`, the relative reference path breaks — must be updated correctly | High | M1/M2 |
| R4 | No security acceptance tests exist; claims of handle-based TOCTOU protection and verified process-tree containment are unsubstantiated | Critical | Plan B, not Plan A |
| R5 | `SQLitePCLRaw.lib.e_sqlite3 2.1.10` vulnerability GHSA-2m69-gcr7-jv3q (NU1903 warning) | Medium | Planned remediation, not executed; do not update packages |
| R6 | Placeholder `UnitTest1.cs` in `Processes.Tests` and `Security.Tests` provides no real coverage | Medium | Plan B |
| R7 | Unused `Processes → Security` project reference creates unnecessary coupling | Low | Removed in Plan A |
| R8 | `worktree-enable-windows-targeting` branch does not exist | Low | Not assumed |
| R9 | Multi-solution registration: same project in multiple `.slnx` files — no build issue, but ownership clarity needed | Low | Addressed in Section 3.4 |

### 10.2 Approval gates

| Gate | What is being authorized | Separate approval? |
|---|---|---|
| G1 | **Plan A — Structural migration**: move Platform libraries and tests, update references and solutions, verify builds and existing tests | YES — separate from G2 |
| G2 | **Plan B — M1 completion**: implement tests, security acceptance tests, verify Job Objects/path validation/redaction, resolve SQLite vulnerability | YES — separate from G1 |
| G3 | TFM retargeting: Platform net11.0 → net10.0 | YES — part of G1 or separate |
| G4 | `Nova.Autopilot.Storage` Contracts reference path update after Contracts moves | YES — part of G1 |
| G5 | Creation of `Platform/Nova.Platform.slnx` | YES — part of G1 |
| G6 | Removal of unused `Processes → Security` reference | YES — part of G1 |
| G7 | Branch creation (`platform-migration-plan-a` or alternative) | YES — separate |
| G8 | Worktree creation at approved location | YES — separate |
| G9 | Merge of migration results back to `main` | YES — separate, post-verification |

### 10.3 Open issues (informational)

| Issue | Detail |
|---|---|
| VISION_BASELINE.md physical verification | `Documentation/Technical/VISION_BASELINE.md` (NOVA-VISION-001) referenced as immutable baseline; physical location not yet verified |
| Protected path | `NovaOS.Builder/Documentation/Vision/` must never be read, edited, moved, renamed, deleted, or regenerated |
| NØVA OS adoption of Platform | Separate future workstream; not part of M1 |
| M1 scope exclusions | No Git/worktree orchestration, no agent integration, no autonomous loop, no Web API, no Web UI |

---

## Final Statement

**No implementation or migration has been performed.** This document is a read-only execution specification for Plan A (Structural Migration of NØVA Platform Layer). No files were created, modified, moved, or deleted. No git commands were executed beyond read-only inspection. No build or test commands were run as part of this specification (previous verification results from Migration Plan Revision 2 are cited where relevant).

**Explicit user authorization is required before any migration execution begins.** Plan A and Plan B require separate approvals; approval for Plan A does not imply approval for Plan B.

Awaiting explicit user authorization for Plan A (structural migration) and/or Plan B (M1 completion).
