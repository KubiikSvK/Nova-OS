# NØVA Ecosystem — Plan A Final Execution Specification Revision 4

**Date:** 2026-12-18  
**Repository root:** `C:\Users\jvane\Projekty\NOVA-OS`  
**Authorization scope:** READ ONLY review. Do not execute Plan A. Do not execute Plan B. Do not move or copy project files. Do not modify the existing specification. Do not modify any project or solution. Do not create branches or worktrees. Do not stage or commit. Do not merge or push. Do not run destructive Git commands. Do not modify NØVA OS. Do not modify immutable baseline documentation. Do not read or modify protected `NovaOS.Builder/Documentation/Vision/`.

This document revises `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md`. The previous specifications (Rev 2 and Rev 3) are preserved unchanged. All corrections below are documented in the change summary (Section 11).

---

## Change Summary (Revision 4 vs Revision 3)

| # | Area | Error in Rev 3 | Correction in Rev 4 |
|---|------|----------------|---------------------|
| R1 | Target directory structure (Section 2) | Showed NØVA OS projects under a `NovaOS/` parent directory | Corrected: `NovaOS.Shared.Contracts/`, `NovaOS.Builder/`, `NovaOS.Welcome/`, `NovaOS.ControlCenter/` exist directly at repo root with no `NovaOS/` parent (Glob-verified) |
| R2 | File inventory arithmetic (Sections 5, 11) | Section 11 table claimed "5 Contracts + ... = 26" but 5+7+4+5+2+2=25; Contracts actually has 6 files | Corrected: 6 Contracts files; recalculated Category A = 25, Category B (moves) = 1, Category B (in-place) = 3, Category C = 1; total moved = 26 |
| R3 | TFM authorization ambiguity (Sections 1.1, 5, 6, 9) | Conflated architectural target `net10.0` with permission to modify project files; did not enumerate affected csproj files; did not state whether TFM is part of Plan A | Corrected: `net10.0` is architectural target only; enumerates all six Platform csproj files affected; explicitly states TFM retargeting (net11.0→net10.0) requires separate G3 approval and is NOT part of base Plan A migration |
| R4 | Baseline build claims (Sections 6.3, 9.4) | Claimed full `NovaOS.slnx` baseline build verified (~14s, 0 errors, 0 warnings) | Corrected: full `NovaOS.slnx` baseline build is NOT VERIFIED; only `NovaOS.Builder.csproj` individual build was verified (SUCCESS, 0 errors, 0 warnings, ~22s); removed ~14s claim |
| R5 | Warning expectations (Section 10) | Section 9.4 expected Autopilot build to have 0 warnings, but NU1903 SQLitePCLRaw warning exists | Corrected: distinguishes pre-existing NU1903 warning, newly introduced warnings, and build errors; Autopilot build expectations account for NU1903 |
| R6 | Current vs target ProjectReference paths (Section 4.2) | Conflated current locations (under `NOVA-Development-Autopilot/src/` and `tests/`) with target locations (under `Platform/src/` and `Platform/tests/`); claimed Processes.csproj currently references Contracts + Diagnostics + Security | Corrected: clearly distinguishes current vs target locations; Processes.csproj actually references only Contracts (no Security reference exists to remove); verifies relative path `..\..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` |

---

## 1. Final Architecture and Ownership

### 1.1 Fixed architectural decisions

| Decision | Status |
|---|---|
| NØVA Platform Layer is an independent architectural pillar | Fixed |
| Physical root is `Platform/` at repository root | Fixed |
| NØVA OS and NØVA Development Autopilot are independent products | Fixed |
| Both products may reference Platform | Fixed |
| Platform must never reference either product | Fixed |
| NØVA OS must never depend on Autopilot | Fixed |
| `NovaOS.slnx` remains the canonical NØVA OS solution | Fixed |
| Root `NOVA-Development-Autopilot.slnx` becomes the canonical Autopilot solution | Fixed |
| `Platform/Nova.Platform.slnx` becomes the canonical Platform solution | Fixed |
| Platform libraries architectural target TFM: `net10.0` | Fixed (architectural target only — see Section 3.1 for approval status) |
| `Nova.Autopilot.Storage` remains Autopilot-owned | Fixed |
| Storage references `Nova.Platform.Contracts` directly through ProjectReference | Fixed |
| Processes.csproj references only Contracts (no Security reference exists in current file; nothing to remove) | Fixed |
| Processes retains reference to Contracts only | Fixed |
| Do not introduce unnecessary abstractions or duplicate contracts | Fixed |
| Plan A and Plan B remain completely separate approvals | Fixed |

### TFM approval status (G3) — Corollary to decision "Platform libraries use net10.0"

The architectural target TFM for Platform libraries is `net10.0`. All six Platform csproj files currently target `net11.0`:

| # | Platform csproj file | Current TFM | Architectural target TFM |
|---|---|---|---|
| 1 | `Platform/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj` | net11.0 | net10.0 |
| 2 | `Platform/src/Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj` | net11.0 | net10.0 |
| 3 | `Platform/src/Nova.Platform.Security/Nova.Platform.Security.csproj` | net11.0 | net10.0 |
| 4 | `Platform/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` | net11.0 | net10.0 |
| 5 | `Platform/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` | net11.0 | net10.0 |
| 6 | `Platform/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` | net11.0 | net10.0 |

**TFM retargeting is NOT part of base Plan A.** It requires a separate approval gate (G3). Base Plan A migrates files without changing TFM. If G3 is approved separately, the six csproj files above are additionally modified (net11.0 → net10.0). Plan A must not change TFM merely to suppress warnings or without explicit G3 authorization.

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

All paths relative to repository root `C:\Users\jvane\Projekty\NOVA-OS`. **Corrected (R1): NØVA OS projects exist directly at repo root — there is no `NovaOS/` parent directory.**

```
Repository root
├── NovaOS.slnx                              [CANONICAL NØVA OS SOLUTION — unchanged]
├── NovaOS.Shared.Contracts/                 [existing — unchanged, at repo root]
├── NovaOS.Builder/                          [existing — unchanged, at repo root]
├── NovaOS.Welcome/                          [existing — unchanged, at repo root]
├── NovaOS.ControlCenter/                    [existing — unchanged, at repo root]
├── NOVA-Development-Autopilot.slnx          [CANONICAL AUTOPILOT SOLUTION — Storage + Storage.Tests only]
├── NOVA-Development-Autopilot/              [existing — untracked, Autopilot-owned]
│   ├── src/
│   │   ├── Nova.Platform.Contracts/         [to be moved to Platform/src/]
│   │   ├── Nova.Platform.Diagnostics/       [to be moved to Platform/src/]
│   │   ├── Nova.Platform.Security/          [to be moved to Platform/src/]
│   │   ├── Nova.Platform.Processes/         [to be moved to Platform/src/]
│   │   └── Nova.Autopilot.Storage/          [stays — not moved]
│   └── tests/
│       ├── Nova.Platform.Processes.Tests/   [to be moved to Platform/tests/]
│       ├── Nova.Platform.Security.Tests/    [to be moved to Platform/tests/]
│       └── Nova.Autopilot.Storage.Tests/     [stays — not moved]
├── Platform/                                [NEW — independent Platform root]
│   ├── Nova.Platform.slnx                   [NEW — canonical Platform solution]
│   ├── src/
│   │   ├── Nova.Platform.Contracts/
│   │   ├── Nova.Platform.Diagnostics/
│   │   ├── Nova.Platform.Security/
│   │   └── Nova.Platform.Processes/
│   └── tests/
│       ├── Nova.Platform.Processes.Tests/
│       └── Nova.Platform.Security.Tests/
├── PLAN_A_FINAL_EXECUTION_SPECIFICATION.md  [untracked artifact — preserve]
├── PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md [untracked artifact — preserve]
├── PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV4.md [this document — untracked artifact — preserve]
├── NOVA_Autopilot_Documentation/            [untracked, preserved]
└── .claude/                                 [untracked, preserved]
```

### 2.1 Files NOT moved (explicitly preserved)

- `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/` — Autopilot-owned, stays in place
- `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/` — Autopilot-owned, stays in place
- `NovaOS.Shared.Contracts/`, `NovaOS.Builder/`, `NovaOS.Welcome/`, `NovaOS.ControlCenter/` — NØVA OS products at repo root, untouched
- `NovaOS.slnx` — stays at repo root, unchanged
- `NOVA_Autopilot_Documentation/` — untracked, preserved
- `.claude/` — untracked, preserved
- `NOVA-Development-Autopilot.slnx` — stays at repo root, gets populated with Storage + Storage.Tests only (M3)
- `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md` — untracked artifact, preserved
- `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md` — previous specification, preserved
- `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV4.md` — this document, untracked artifact, preserved

---

## 3. Canonical Solution Contents

### 3.1 NovaOS.slnx (NØVA OS — canonical, unchanged)

Preserve exactly its existing four projects. **No changes.**

### 3.2 NOVA-Development-Autopilot.slnx (Autopilot — canonical, currently empty)

Register **only** these two projects:

| Project | Path |
|---|---|
| Nova.Autopilot.Storage | `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/Nova.Autopilot.Storage.csproj` |
| Nova.Autopilot.Storage.Tests | `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj` |

**Platform projects are NOT registered in the Autopilot solution.** MSBuild resolves their transitive ProjectReferences independently. Platform maintains its own canonical solution (`Platform/Nova.Platform.slnx`).

Do **not** register NØVA OS product projects.

### 3.3 Platform/Nova.Platform.slnx (Platform — canonical, new)

Register these six projects:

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

Registering the same project in multiple `.slnx` files is supported by MSBuild and Visual Studio. Each solution builds independently; there is no coupling between solutions through project registration. In this plan, no project is registered in more than one solution:
- NØVA OS projects → only in `NovaOS.slnx`
- Autopilot Storage projects → only in `NOVA-Development-Autopilot.slnx`
- Platform projects → only in `Platform/Nova.Platform.slnx`

This avoids any ambiguity about ownership or build orchestration.

---

## 4. Exact ProjectReference Mapping

### 4.1 Path depth verification (mathematical)

| Project | Directory depth below repo root | Levels up to reach root |
|---|---|---|
| `Nova.Autopilot.Storage.csproj` (current) | `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/` | 3 (`..\..\..\`) |
| `Nova.Autopilot.Storage.Tests.csproj` (current) | `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/` | 3 (`..\..\..\`) |
| `Nova.Platform.Contracts.csproj` (target) | `Platform/src/Nova.Platform.Contracts/` | — |

**Correct relative path** from both Storage and Storage.Tests directories to `Nova.Platform.Contracts.csproj`:

```
..\..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj
```

My Revision 2 specification incorrectly used `..\..\` (2 levels). That would resolve to `NOVA-Development-Autopilot\Platform\src\...` which does not exist. The correct path uses `..\..\..\` (3 levels).

### 4.2 Current → target ProjectReference state (R6)

Current locations are under `NOVA-Development-Autopilot/src/` and `tests/`; target locations are under `Platform/src/` and `Platform/tests/`. The relative path string for sibling references under `Platform/src/` is identical to the current string, but it resolves from the new `Platform/` base.

| # | Project file | Current location | Current ProjectReferences | Target location | Target ProjectReferences | Change |
|---|---|---|---|---|---|---|
| 1 | Nova.Platform.Contracts.csproj | `NOVA-Development-Autopilot/src/Nova.Platform.Contracts/` | None | `Platform/src/Nova.Platform.Contracts/` | None | None (move only) |
| 2 | Nova.Platform.Diagnostics.csproj | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | `Platform/src/Nova.Platform.Diagnostics/` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Path string unchanged (sibling ref under `src/`) |
| 3 | Nova.Platform.Security.csproj | `NOVA-Development-Autopilot/src/Nova.Platform.Security/` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | `Platform/src/Nova.Platform.Security/` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Path string unchanged (sibling ref under `src/`) |
| 4 | Nova.Platform.Processes.csproj | `NOVA-Development-Autopilot/src/Nova.Platform.Processes/` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | `Platform/src/Nova.Platform.Processes/` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Path string unchanged. **Rev 3 incorrectly claimed current refs were "Contracts + Diagnostics + Security"; actual file references only Contracts. No Security reference exists to remove.** |
| 5 | Nova.Platform.Processes.Tests.csproj | `NOVA-Development-Autopilot/tests/Nova.Platform.Processes.Tests/` | None (placeholder) | `Platform/tests/Nova.Platform.Processes.Tests/` | `..\..\src\Nova.Platform.Processes\Nova.Platform.Processes.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | **Project references added** |
| 6 | Nova.Platform.Security.Tests.csproj | `NOVA-Development-Autopilot/tests/Nova.Platform.Security.Tests/` | `..\..\src\Nova.Platform.Security\Nova.Platform.Security.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | `Platform/tests/Nova.Platform.Security.Tests/` | `..\..\src\Nova.Platform.Security\Nova.Platform.Security.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Path string unchanged (sibling refs under `src/`) |
| 7 | Nova.Autopilot.Storage.csproj | `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | (stays in place) | `..\..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | **Path corrected: 2→3 levels up (in-place M1)** |
| 8 | Nova.Autopilot.Storage.Tests.csproj | `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/` | `..\..\src\Nova.Autopilot.Storage\Nova.Autopilot.Storage.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | (stays in place) | Storage path unchanged; Contracts → `..\..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | **Contracts path corrected: 2→3 levels up (in-place M2)** |

Storage→Contracts relative path verified: Storage is 3 levels below repo root, so `..\..\..\` reaches root, then `Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj`.

---

## 5. File-by-File Migration Manifest

### 5.1 Corrected file count: 26 files to move

The Revision 2 spec claimed 27 files. Verified against actual source inventory: **26 files** (excluding `obj/` and `bin/` generated artifacts). **Corrected (R2): Contracts has 6 files, not 5.**

| # | Source path | Destination path | Category |
|---|---|---|---|
| 1 | `NOVA-Development-Autopilot/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj` | `Platform/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj` | A (moved, unchanged) |
| 2 | `.../Contracts/Class1.cs` | `Platform/src/Nova.Platform.Contracts/Class1.cs` | A |
| 3 | `.../Contracts/ErrorCodes.cs` | `Platform/src/Nova.Platform.Contracts/ErrorCodes.cs` | A |
| 4 | `.../Contracts/Enums.cs` | `Platform/src/Nova.Platform.Contracts/Enums.cs` | A |
| 5 | `.../Contracts/CorrelationId.cs` | `Platform/src/Nova.Platform.Contracts/CorrelationId.cs` | A |
| 6 | `.../Contracts/Result.cs` | `Platform/src/Nova.Platform.Contracts/Result.cs` | A |
| 7 | `NOVA-Development-Autopilot/src/Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj` | `Platform/src/Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj` | A |
| 8 | `.../Diagnostics/Redactor.cs` | `Platform/src/Nova.Platform.Diagnostics/Redactor.cs` | A |
| 9 | `.../Diagnostics/LogEvent.cs` | `Platform/src/Nova.Platform.Diagnostics/LogEvent.cs` | A |
| 10 | `.../Diagnostics/ILogger.cs` | `Platform/src/Nova.Platform.Diagnostics/ILogger.cs` | A |
| 11 | `.../Diagnostics/InMemoryLogger.cs` | `Platform/src/Nova.Platform.Diagnostics/InMemoryLogger.cs` | A |
| 12 | `.../Diagnostics/HealthCheck.cs` | `Platform/src/Nova.Platform.Diagnostics/HealthCheck.cs` | A |
| 13 | `.../Diagnostics/Usings.cs` | `Platform/src/Nova.Platform.Diagnostics/Usings.cs` | A |
| 14 | `NOVA-Development-Autopilot/src/Nova.Platform.Security/Nova.Platform.Security.csproj` | `Platform/src/Nova.Platform.Security/Nova.Platform.Security.csproj` | A |
| 15 | `.../Security/Usings.cs` | `Platform/src/Nova.Platform.Security/Usings.cs` | A |
| 16 | `.../Security/Contracts.cs` | `Platform/src/Nova.Platform.Security/Contracts.cs` | A |
| 17 | `.../Security/WindowsPathValidator.cs` | `Platform/src/Nova.Platform.Security/WindowsPathValidator.cs` | A |
| 18 | `NOVA-Development-Autopilot/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` | `Platform/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` | A |
| 19 | `.../Processes/Usings.cs` | `Platform/src/Nova.Platform.Processes/Usings.cs` | A |
| 20 | `.../Processes/ProcessResult.cs` | `Platform/src/Nova.Platform.Processes/ProcessResult.cs` | A |
| 21 | `.../Processes/ISafeProcessRunner.cs` | `Platform/src/Nova.Platform.Processes/ISafeProcessRunner.cs` | A |
| 22 | `.../Processes/SafeProcessRunner.cs` | `Platform/src/Nova.Platform.Processes/SafeProcessRunner.cs` | A |
| 23 | `NOVA-Development-Autopilot/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` | `Platform/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` | B (Project references added) |
| 24 | `.../Processes.Tests/UnitTest1.cs` | `Platform/tests/Nova.Platform.Processes.Tests/UnitTest1.cs` | A |
| 25 | `NOVA-Development-Autopilot/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` | `Platform/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` | A |
| 26 | `.../Security.Tests/UnitTest1.cs` | `Platform/tests/Nova.Platform.Security.Tests/UnitTest1.cs` | A |

**Category A (moved, content unchanged): 25 files**  
**Category B (intentionally modified by move — references added): 1 file** (`Nova.Platform.Processes.Tests.csproj`)  
**Files modified in place (3, all Category B):**  
- M1 `Nova.Autopilot.Storage.csproj` — Contracts ProjectReference path `..\..\` → `..\..\..\Platform\...`  
- M2 `Nova.Autopilot.Storage.Tests.csproj` — Contracts ProjectReference path `..\..\src\...` → `..\..\..\Platform\...`  
- M3 `NOVA-Development-Autopilot.slnx` — populated with Storage + Storage.Tests (from empty)  
**Files created (1, Category C):**  
- M4 `Platform/Nova.Platform.slnx` — new Platform solution with 6 projects  

**TFM retargeting (net11.0→net10.0):** Affects 6 Platform csproj files (Contracts, Diagnostics, Security, Processes, Processes.Tests, Security.Tests). Conditional on separate G3 approval — NOT part of base Plan A migration.

### 5.2 Files modified in place

| # | File | Modification | Category |
|---|---|---|---|
| M1 | `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/Nova.Autopilot.Storage.csproj` | Update Contracts ProjectReference: `..\Nova.Platform.Contracts\...` → `..\..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | B (intentionally modified) |
| M2 | `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj` | Update Contracts ProjectReference: `..\..\src\Nova.Platform.Contracts\...` → `..\..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | B |
| M3 | `NOVA-Development-Autopilot.slnx` | Register Nova.Autopilot.Storage and Nova.Autopilot.Storage.Tests (populate from empty) | B |

### 5.3 Files created

| # | File | Content source | Category |
|---|---|---|---|
| M4 | `Platform/Nova.Platform.slnx` | Approved solution manifest (6 Platform projects) | C (newly created) |

### 5.4 Files NOT touched

All `NovaOS/` project files and source (at repo root), all `NovaOS/` per-project `.slnx` files, `NovaOS.slnx`, `NOVA_Autopilot_Documentation/`, `.claude/`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV4.md`, and all `Nova.Autopilot.Storage/` source files (except the two csproj path updates in M1, M2).

---

## 6. Backup and Integrity Strategy

### 6.1 Three-category SHA-256 verification

**Category A — Files moved without content changes (25 files):**
- Compute SHA-256 of each source file before migration.
- After move, compute SHA-256 of each destination file.
- **Pass criterion:** Every destination hash matches its source hash exactly.

**Category B — Files intentionally modified (4 files: 1 moved + 3 in-place):**
- `Nova.Platform.Processes.Tests.csproj` (moved, references added): verify only the expected ProjectReferences are present.
- M1, M2, M3 (in-place): back up original content before modification. After modification, compare against original backup. **Pass criterion:** Only the explicitly authorized changes are present (e.g., Contracts path updated from `..\..\` to `..\..\..\`; project references added; slnx populated). Produce an exact expected diff for each modified file.
- Do **not** require unchanged hashes — intentional changes are expected.

**Category C — Newly created files (1: Platform/Nova.Platform.slnx):**
- Verify content against the approved solution/project manifest.
- **Pass criterion:** File contains exactly the 6 registered Platform projects with correct paths, no NØVA OS or Autopilot projects.

**TFM retargeting (conditional, G3):** If G3 is separately approved, the 6 Platform csproj files are additionally modified (net11.0 → net10.0). Verify only the TFM property changed; no other content changes.

### 6.2 Backup requirement

Back up every file that will be modified (M1–M3) and every file that will be moved (26 files) to a location **outside the repository**. Backups must be complete byte-for-byte copies. Store the SHA-256 inventory alongside backups.

### 6.3 Pre-migration capture (read-only) — Corrected (R4)

1. File inventory: enumerate all 26 move-source files + 3 modify-target files + 1 create-target file.
2. SHA-256 hashes: compute for all files above.
3. Baseline git state: `git status --short`, `git branch -a`, `git worktree list`, `git stash list`.
4. Baseline build: **`dotnet build NovaOS.slnx` — NOT VERIFIED as a full solution.** Only `NovaOS.Builder.csproj` individual build was verified (SUCCESS, 0 errors, 0 warnings, ~22s). Do not claim full-slnx baseline build results unless newly obtained.

---

## 7. Strengthened Rollback Decision Tree

```
START: Migration execution begins

├─ Step 1: Capture pre-migration inventory + SHA-256 hashes + backups (outside repo)
│          ↓ (all captured successfully)
├─ Step 2: Create Platform/ directory structure
│          ↓
├─ Step 3: Move 26 source files (Categories A + B)
│          ↓
├─ Step 4: Modify M1, M2, M3 in place (Category B)
│          ↓
├─ Step 5: Create M4 = Platform/Nova.Platform.slnx (Category C)
│          ↓
└─ Step 6: Verify (Category A hashes match; Category B diffs are exactly as expected;
           Category C matches manifest; build all 3 solutions; run existing tests)

          ↓
   ┌──────┴──────┐
   │  ALL PASS   │  ANY FAIL
   └──────┬──────┘
          ↓
   AWAIT USER APPROVAL   →   ROLLBACK TRIGGERED
   (Plan B separate)         ↓
                              │
                    ┌─────────┴─────────┐
                    │ Before any restore │
                    │ or delete:         │
                    │ - Verify exact file│
                    │   identity (hash)  │
                    │ - Verify current   │
                    │   contents against │
                    │   expected migration│
                    │   state            │
                    │ - Stop if unexpected│
                    │   modifications    │
                    │   exist            │
                    └─────────┬─────────┘
                              ↓
                    ┌─────────┴─────────┐
                    │ Unexpected changes │
                    │ detected?          │
                    └─────────┬─────────┘
              YES ┌───────────┴───────────┐ NO
                  ↓                       ↓
          HALT ROLLBACK         Proceed with rollback:
          Alert user.           R1–R8 below.
          Do not proceed.

ROLLBACK STEPS (never destructive git; never overwrite user changes):

R1. Compare current filesystem state against pre-migration inventory + SHA-256 hashes.
    If any file differs from expected migration state beyond intended changes, STOP and alert user.

R2. Restore all 26 moved files from backups to original locations under
    NOVA-Development-Autopilot/src/Nova.Platform.*/ and
    NOVA-Development-Autopilot/tests/Nova.Platform.*.Tests/.

R3. Restore M1 (Nova.Autopilot.Storage.csproj) from backup.

R4. Restore M2 (Nova.Autopilot.Storage.Tests.csproj) from backup.

R5. Restore M3 (NOVA-Development-Autopilot.slnx) from backup (empty state).

R6. Delete M4 (Platform/Nova.Platform.slnx) ONLY if it was created by this migration.

R7. Delete Platform/ directory ONLY if every file inside it is verified as migration-created.
    Never delete the entire Platform directory blindly. Never delete or overwrite files
    not explicitly created by the migration.

R8. Verify original repository state:
    - Filesystem inventory matches pre-migration baseline.
    - SHA-256 hashes of restored files match pre-migration backups.
    - No new modifications beyond original untracked items.
    - Rebuild NovaOS.slnx — confirm 0 errors, 0 warnings (full slnx build NOT VERIFIED as baseline;
      only NovaOS.Builder.csproj individual build was verified).

ROLLBACK COMPLETE → Await further user instructions.
```

### 7.4 Safe procedure for preserving untracked user content

Before any rollback delete operation:
1. Enumerate all untracked files in the repository.
2. Compare against the known baseline (`.claude/`, `NOVA-Development-Autopilot.slnx`, `NOVA-Development-Autopilot/`, `NOVA_Autopilot_Documentation/`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV4.md`).
3. If any unexpected untracked files exist, do not delete them — alert the user.
4. Never use `git clean`, `git reset`, `git checkout`, `git restore`, `git revert`, or broad staging.

---

## 8. Git/Worktree Execution Strategy

### 8.1 Current repository state (read-only, verified)

| Item | Value |
|---|---|
| Current branch | `main` (only local branch) |
| Remote branches | `origin/HEAD -> origin/main`, `origin/main` |
| Worktrees | One main worktree at repo root (commit 67548e9) |
| Stashes | None |
| Untracked items | `.claude/`, `NOVA-Development-Autopilot.slnx`, `NOVA-Development-Autopilot/`, `NOVA_Autopilot_Documentation/`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV4.md` |
| `worktree-enable-windows-targeting` branch | Does NOT exist locally or remotely |

### 8.2 Why migration must not run on `main`

`main` is the production baseline. The migration involves moving 26 files, modifying 3 files in place, and creating a new solution file. If any step fails mid-way, `main` would be left in an inconsistent partially-migrated state with no clean way to revert without destructive git commands (which are forbidden).

### 8.3 Recommended branch name

`platform-migration-plan-a`

### 8.4 Recommended worktree location

A worktree at `C:\Users\jvane\Projekty\NOVA-OS-Platform-Migration` (sibling to the main repo, not nested inside it). Location pending user approval.

### 8.5 Untracked file handling — precise non-destructive procedure

The current source directory `NOVA-Development-Autopilot/` is **untracked**. A new Git worktree created from `main` will **not** automatically contain this directory.

**Procedure:**

1. **Capture complete source inventory and SHA-256 hashes** of all files under `NOVA-Development-Autopilot/` (source, tests, csproj files) plus the root-level `NOVA-Development-Autopilot.slnx`.

2. **Create the approved worktree** from `main` at the approved location. The worktree will contain only tracked files from `main` — it will NOT contain `NOVA-Development-Autopilot/`, `NOVA-Development-Autopilot.slnx`, `.claude/`, `NOVA_Autopilot_Documentation/`, or the specification files.

3. **Copy the required untracked source content into the worktree without modifying the original:**
   - Copy `NOVA-Development-Autopilot/src/` → worktree `NOVA-Development-Autopilot/src/`
   - Copy `NOVA-Development-Autopilot/tests/` → worktree `NOVA-Development-Autopilot/tests/`
   - Copy `NOVA-Development-Autopilot.slnx` → worktree root
   - Do NOT move or delete from the original location.

4. **Verify the copied content against the source inventory** (SHA-256 comparison).

5. **Preserve all original untracked files** — the originals at the main repo location remain untouched.

6. **Stop if destination files already exist unexpectedly** — if any file in the worktree destination already exists with different content, halt and alert the user.

**Explicitly accounted for:**
- `.claude/` — untracked, preserved at original location; not copied to worktree (not needed for migration)
- `NOVA-Development-Autopilot.slnx` — untracked at repo root; copied to worktree root; populated by migration
- `NOVA-Development-Autopilot/` — untracked; source content copied to worktree; originals preserved
- `NOVA_Autopilot_Documentation/` — untracked, preserved at original location
- `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md` — untracked artifact, preserved
- `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md` — previous specification, preserved
- `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV4.md` — this document, untracked artifact, preserved

### 8.6 Required preconditions

1. User explicit approval to create branch `platform-migration-plan-a`.
2. User explicit approval to create worktree at approved location.
3. User confirmation that existing untracked files will be preserved and copied (not moved) into the worktree.
4. Pre-migration inventory, SHA-256 hashes, and backups completed and stored outside the repository.
5. All verification checkpoints pass on the migration branch/worktree.

### 8.7 Required user approvals (Git/worktree)

| Approval | Action |
|---|---|
| GA1 | Create branch `platform-migration-plan-a` from `main` |
| GA2 | Create worktree at approved location |
| GA3 | Confirm untracked files copy (not move) strategy |
| GA4 | Confirm pre-migration inventory/hashes/backups complete |
| GA5 | Authorize migration execution on the branch/worktree (not on main) |
| GA6 | Authorize merge of migration results back to `main` (separate, post-verification) |
| G3 | Authorize TFM retargeting (net11.0→net10.0) for the six Platform csproj files (separate from Plan A) |

### 8.8 Execution constraints (no git mutations)

- Do not create branches or worktrees without explicit user approval (GA1, GA2).
- Do not stage, commit, merge, or push anything.
- Do not use `git clean`, `git reset`, `git checkout`, `git restore`, `git revert`.
- Do not use broad staging commands (`git add -A`).
- All git operations are read-only until explicitly authorized.

---

## 9. Build and Test Output Isolation

### 9.1 Generated output acknowledgment

`dotnet build` and `dotnet test` generate `bin/` and `obj/` directories, NuGet cache entries, and other build artifacts. These are **not** source file modifications, but they are filesystem changes that must be isolated from the original working directory and user data.

### 9.2 Isolation strategy

| Aspect | Approach |
|---|---|
| Build outputs | Run builds in the worktree (separate directory from main repo). `bin/` and `obj/` generated under worktree paths do not affect the original repo. |
| Test outputs | Run tests in the worktree. Test results (TRX, XML, console output) captured in worktree. |
| NuGet cache | Shared NuGet cache is read-only for restore purposes; no packages are added, removed, or updated. |
| Source files | No source files modified merely to suppress warnings. Existing NU1903 warning is acknowledged and left as-is. |
| Project settings | No project or package settings changed to suppress existing warnings. TFM not changed without separate G3 approval. |

### 9.3 Verification commands (run in worktree, not main repo)

```powershell
# Platform solution build
dotnet build "Platform/Nova.Platform.slnx"

# Autopilot solution build
dotnet build "NOVA-Development-Autopilot.slnx"

# NØVA OS solution build
dotnet build "NovaOS.slnx"

# Existing Storage tests
dotnet test "NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj"

# Existing Platform tests (placeholders)
dotnet test "Platform/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj"
dotnet test "Platform/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj"
```

### 9.4 Expected results — Corrected (R4, R5)

| Command | Expected outcome |
|---|---|
| `dotnet build Platform/Nova.Platform.slnx` | To be verified (Plan A not yet executed); 0 errors target; warnings only if pre-existing |
| `dotnet build NOVA-Development-Autopilot.slnx` | To be verified (Plan A not yet executed); 0 errors target |
| `dotnet build NovaOS.slnx` | **Full-slnx baseline build NOT VERIFIED.** Only `NovaOS.Builder.csproj` individual build verified: SUCCESS, 0 errors, 0 warnings, ~22s. Remove ~14s full-slnx claim unless new evidence obtained. |
| `dotnet test Storage.Tests` | 12 tests pass (existing) |
| `dotnet test Processes.Tests` | 1 placeholder test passes |
| `dotnet test Security.Tests` | 1 placeholder test passes |

---

## 10. Warning Expectations — Corrected (R5)

| Warning type | Source | Plan A action |
|---|---|---|
| **Existing known warning** | NU1903 — SQLitePCLRaw.lib.e_sqlite3 2.1.10 (GHSA-2m69-gcr7-jv3q) in Autopilot build | **Acknowledged, left as-is.** Plan A must NOT update dependencies or silently remediate this vulnerability. Remediation is planned separately, not executed. Autopilot build expectations must account for this pre-existing warning — it is not a "newly introduced" warning. |
| **Newly introduced warning** | Any warning not present in baseline build | Must be investigated; not silently ignored. |
| **Build error** | Any MSBuild/CSC error | Blocks migration; triggers rollback. |

**Rule:** Plan A must not update dependencies or modify project settings merely to suppress existing warnings. The NU1903 warning is pre-existing and documented; it remains unchanged. TFM changes are not used for warning suppression.

---

## 11. Manifest Accounting — Corrected (R2)

Revision 2 claimed: 27 files moved, 4 files modified in place. Revision 3 Section 11 table claimed "5 Contracts + 7 Diagnostics + 4 Security + 5 Processes + 2 Processes.Tests + 2 Security.Tests = 26 files" but 5+7+4+5+2+2=25; Contracts actually has 6 files.

**Corrected accounting:**

| Category | Count | Details |
|---|---|---|
| Files moved (source → Platform/) | **26** | 6 Contracts + 7 Diagnostics + 4 Security + 5 Processes + 2 Processes.Tests + 2 Security.Tests = 26 files (csproj + .cs, excluding obj/bin) |
| Of which Category A (moved, unchanged) | **25** | All moved files except `Nova.Platform.Processes.Tests.csproj` |
| Of which Category B (moved, refs added) | **1** | `Nova.Platform.Processes.Tests.csproj` — ProjectReferences added |
| Files modified in place | **3** | M1 Storage.csproj, M2 Storage.Tests.csproj, M3 NOVA-Development-Autopilot.slnx |
| Files created (new) | **1** | M4 Platform/Nova.Platform.slnx |
| TFM retargeting (conditional, G3 — NOT part of base Plan A) | **6** Platform csproj | Contracts, Diagnostics, Security, Processes, Processes.Tests, Security.Tests (net11.0→net10.0, separate approval) |

The 27-file count in Rev 2 was incorrect — the verified source inventory shows 26 movable files. The "5 Contracts" figure in Rev 3 Section 11 was incorrect — Contracts has 6 files (6+7+4+5+2+2=26). The "4 files modified in place" from Rev 2 was incorrect — M4 is a new file creation, not a modification of an existing file; correct split is 3 in-place modifications + 1 new file.

---

## 12. Final Status Declaration

**No implementation or migration has been performed.**

This document (`PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV4.md`) is a read-only review and revision of the previous specifications. It exists as an untracked artifact in the repository root alongside `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md` and `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md`. All three documents are preserved and must not be deleted or overwritten.

No project files were moved, copied, or modified. No solution files were changed. No branches or worktrees were created. No git staging, commits, merges, or pushes were performed. No NØVA OS projects were modified. No immutable baseline documentation was touched. The protected path `NovaOS.Builder/Documentation/Vision/` was not read or modified.

**Explicit user authorization is required before any Plan A execution begins.** Plan A and Plan B require separate approvals; approval for Plan A does not imply approval for Plan B. TFM retargeting (G3) requires a separate approval distinct from Plan A.

Awaiting explicit user authorization for Plan A (structural migration), Plan B (M1 completion), and/or G3 (TFM retargeting).
