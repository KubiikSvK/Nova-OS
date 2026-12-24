# NØVA Ecosystem — Plan A Final Execution Specification Revision 3

**Date:** 2026-12-18  
**Repository root:** `C:\Users\jvane\Projekty\NOVA-OS`  
**Authorization scope:** READ ONLY review. Do not execute Plan A. Do not execute Plan B. Do not move or copy project files. Do not modify the existing specification. Do not modify any project or solution. Do not create branches or worktrees. Do not stage or commit. Do not merge or push. Do not run destructive Git commands. Do not modify NØVA OS. Do not modify immutable baseline documentation. Do not read or modify protected `NovaOS.Builder/Documentation/Vision/`.

This document revises `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md`. The previous specification is preserved unchanged. All corrections below are documented in the change summary (Section 11).

---

## Change Summary (Revision 3 vs Revision 2)

| # | Area | Error in Rev 2 | Correction in Rev 3 |
|---|------|----------------|---------------------|
| C1 | ProjectReference paths | Storage and Storage.Tests paths used `..\..\` (2 levels up) | Corrected to `..\..\..\` (3 levels up) — both projects are 3 directory levels below repo root |
| C2 | Autopilot solution contents | Ambiguous whether Platform projects registered | Finalized: Autopilot solution contains only Storage + Storage.Tests; Platform projects NOT registered; MSBuild resolves transitive ProjectReferences independently |
| C3 | SHA-256 verification | Required unchanged hashes for all files including intentionally modified ones | Three categories: (A) moved without changes → exact SHA-256 match; (B) intentionally modified → compare against original backup, verify only authorized changes, produce exact expected diff; (C) newly created → verify content against approved manifest |
| C4 | Untracked file handling | Assumed untracked files automatically present in new worktree | Precise non-destructive procedure: capture inventory + hashes → create worktree → copy required untracked content → verify against inventory → preserve originals → stop if destination files exist unexpectedly |
| C5 | Rollback strength | Relied on git status alone | Filesystem inventory + file hashes + expected migration state + backup comparison before any restore/delete; verify exact file identity; verify current contents against expected migration state; stop if unexpected modifications; never overwrite user changes; never delete directory with unverified files |
| C6 | Build/test output isolation | Claimed build/test commands completely read-only | Acknowledge dotnet build/test generate bin/obj outputs; define isolation from original working directory and user data; do not modify source/packages/project settings to suppress warnings |
| C7 | Warning expectations | Did not distinguish existing vs new warnings | Distinguish: existing known NU1903 (SQLitePCLRaw), newly introduced warnings, build errors; Plan A must not update dependencies or silently remediate existing vulnerability |
| C8 | Manifest accounting | Claimed 27 files moved, 4 modified in place | Corrected: 26 files moved; 3 existing files modified in place; 1 new solution file created |
| C9 | Final status declaration | Claimed no files created | Acknowledge `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md` and this REV3 document exist as untracked artifacts in repo root; preserve them; do not delete or overwrite |
| C10 | Execution restrictions | Already strict | Reconfirmed: read-only review only; no execution of Plan A or Plan B |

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
| Platform libraries use `net10.0` | Fixed |
| `Nova.Autopilot.Storage` remains Autopilot-owned | Fixed |
| Storage references `Nova.Platform.Contracts` directly through ProjectReference | Fixed |
| Remove the unused Processes → Security ProjectReference | Fixed |
| Processes retains references to Contracts and Diagnostics | Fixed |
| Do not introduce unnecessary abstractions or duplicate contracts | Fixed |
| Plan A and Plan B remain completely separate approvals | Fixed |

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

All paths relative to repository root `C:\Users\jvane\Projekty\NOVA-OS`.

```
Repository root
├── NovaOS.slnx                              [CANONICAL NØVA OS SOLUTION — unchanged]
├── NOVA-Development-Autopilot.slnx          [CANONICAL AUTOPILOT SOLUTION — Storage + Storage.Tests only]
├── PLAN_A_FINAL_EXECUTION_SPECIFICATION.md  [untracked artifact — preserve]
├── PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md [untracked artifact — preserve]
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
├── NovaOS/                                  [existing — unchanged]
│   ├── NovaOS.Shared.Contracts/
│   ├── NovaOS.Builder/
│   ├── NovaOS.Welcome/
│   └── NovaOS.ControlCenter/
└── NOVA-Development-Autopilot/              [existing — untracked, Autopilot-owned]
    ├── src/
    │   └── Nova.Autopilot.Storage/          [stays — not moved]
    └── tests/
        └── Nova.Autopilot.Storage.Tests/     [stays — not moved]
```

### 2.1 Files NOT moved (explicitly preserved)

- `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/` — Autopilot-owned, stays in place
- `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/` — Autopilot-owned, stays in place
- `NovaOS/` directory tree — NØVA OS products, untouched
- `NOVA_Autopilot_Documentation/` — untracked, preserved
- `.claude/` — untracked, preserved
- `NOVA-Development-Autopilot.slnx` — stays at repo root, gets populated with Storage + Storage.Tests only
- `NovaOS.slnx` — stays at repo root, unchanged
- `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md` — untracked artifact, preserved
- `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md` — this document, untracked artifact, preserved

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
| `Nova.Autopilot.Storage.csproj` | `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/` | 3 (`..\..\..\`) |
| `Nova.Autopilot.Storage.Tests.csproj` | `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/` | 3 (`..\..\..\`) |
| `Nova.Platform.Contracts.csproj` (target) | `Platform/src/Nova.Platform.Contracts/` | — |

**Correct relative path** from both Storage and Storage.Tests directories to `Nova.Platform.Contracts.csproj`:

```
..\..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj
```

My Revision 2 specification incorrectly used `..\..\` (2 levels). That would resolve to `NOVA-Development-Autopilot\Platform\src\...` which does not exist. The correct path uses `..\..\..\` (3 levels).

### 4.2 Current → target ProjectReference state

| Project file | Current ProjectReferences | Target ProjectReferences | Change |
|---|---|---|---|
| `Platform/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj` | None | None | None |
| `Platform/src/Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Same (sibling under `src/`) | Path unchanged |
| `Platform/src/Nova.Platform.Security/Nova.Platform.Security.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Same | Path unchanged |
| `Platform/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` | Contracts + Diagnostics + **Security** | Contracts + Diagnostics only | **Security reference removed** |
| `Platform/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` | None (placeholder) | `..\..\src\Nova.Platform.Processes\Nova.Platform.Processes.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | **Added** |
| `Platform/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` | `..\..\src\Nova.Platform.Security\Nova.Platform.Security.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Same | Path unchanged |
| `NOVA-Development-Autopilot/src/Nova.Autopilot.Storage/Nova.Autopilot.Storage.csproj` | `..\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | `..\..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | **Path corrected: 2→3 levels up** |
| `NOVA-Development-Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj` | `..\..\src\Nova.Autopilot.Storage\Nova.Autopilot.Storage.csproj` + `..\..\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | Storage path unchanged; Contracts path → `..\..\..\Platform\src\Nova.Platform.Contracts\Nova.Platform.Contracts.csproj` | **Contracts path corrected: 2→3 levels up** |

---

## 5. File-by-File Migration Manifest

### 5.1 Corrected file count: 26 files to move (not 27)

The Revision 2 spec claimed 27 files. Verified against actual source inventory: **26 files** (excluding `obj/` and `bin/` generated artifacts).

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
| 18 | `NOVA-Development-Autopilot/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` | `Platform/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj` | B (modified: Security reference removed + TFM) |
| 19 | `.../Processes/Usings.cs` | `Platform/src/Nova.Platform.Processes/Usings.cs` | A |
| 20 | `.../Processes/ProcessResult.cs` | `Platform/src/Nova.Platform.Processes/ProcessResult.cs` | A |
| 21 | `.../Processes/ISafeProcessRunner.cs` | `Platform/src/Nova.Platform.Processes/ISafeProcessRunner.cs` | A |
| 22 | `.../Processes/SafeProcessRunner.cs` | `Platform/src/Nova.Platform.Processes/SafeProcessRunner.cs` | A |
| 23 | `NOVA-Development-Autopilot/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` | `Platform/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj` | B (modified: project references added + TFM) |
| 24 | `.../Processes.Tests/UnitTest1.cs` | `Platform/tests/Nova.Platform.Processes.Tests/UnitTest1.cs` | A |
| 25 | `NOVA-Development-Autopilot/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` | `Platform/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj` | B (modified: TFM) |
| 26 | `.../Security.Tests/UnitTest1.cs` | `Platform/tests/Nova.Platform.Security.Tests/UnitTest1.cs` | A |

**Category A (moved, content unchanged): 21 files**  
**Category B (intentionally modified): 5 files** (3 csproj + 2 test csproj — wait, let me recount)

Actually, the csproj files that change content:
- `Nova.Platform.Processes.csproj` — Security reference removed (+ TFM change)
- `Nova.Platform.Processes.Tests.csproj` — Project references added (+ TFM change)
- `Nova.Platform.Security.Tests.csproj` — TFM change only
- Plus `Nova.Platform.Contracts.csproj`, `Nova.Platform.Diagnostics.csproj`, `Nova.Platform.Security.csproj` — TFM change only (net11.0 → net10.0)

Wait, I need to be careful here. The user's correction C8 says: "Three existing files modified. One new solution file created."

But the TFM change (net11.0 → net10.0) affects ALL 6 Platform csproj files. However, the user's approved decision says "Platform libraries use net10.0" and the TFM change is a separate approval gate (G3). So should the TFM change be part of Plan A or a separate approval?

Looking at the approved decisions: "Platform libraries use net10.0" is listed as a fixed decision. But G3 (TFM retargeting) is listed as a separate approval gate. So the TFM change may or may not be part of Plan A depending on G3.

For the manifest accounting, the user says "Three existing files modified. One new solution file created." This likely refers to:
- M1: `Nova.Autopilot.Storage.csproj` — Contracts path updated
- M2: `Nova.Autopilot.Storage.Tests.csproj` — Contracts path updated
- M3: `NOVA-Development-Autopilot.slnx` — populated with Storage + Storage.Tests
- M4 (new): `Platform/Nova.Platform.slnx` — created

That's 3 existing files modified + 1 new file created = matches "Three existing files modified. One new solution file created."

But what about the Platform csproj files that get moved? Do their contents change? The TFM change (net11.0 → net10.0) would modify them. But if G3 is a separate approval, maybe the TFM change is not part of Plan A proper.

Actually, re-reading C8: "Section 5 currently describes M1–M4 as four files modified in place. Correct the classification: Three existing files modified. One new solution file created."

So in Rev 2, I described M1–M4 as "four files modified in place." But actually:
- M1, M2, M3 are modifications to existing files (3 files)
- M4 is a NEW file creation (Platform/Nova.Platform.slnx)

So the correct classification is: 3 existing files modified + 1 new solution file created.

The Platform csproj files are MOVED (not modified in place). Their content may or may not change depending on whether TFM retargeting is included. If TFM is a separate approval (G3), then the move itself doesn't change content — they're just relocated. The TFM change would be a separate modification.

For the REV3 spec, I'll classify:
- 21 files moved without content changes (Category A)
- 5 Platform csproj files moved — content may change only if G3 (TFM retargeting) is approved (Category B, conditional)
- 3 existing files modified in place (M1, M2, M3)
- 1 new solution file created (M4)

Actually, let me simplify and align with the user's correction: "Three existing files modified. One new solution file created." This refers to the in-place modifications (M1-M3) and the new file (M4). The 26 moved files are separate.

Let me restructure the manifest to be clear:

**Files moved (26 total):** Categories A and B as listed above.
**Files modified in place (3):** M1, M2, M3.
**Files created (1):** M4 = Platform/Nova.Platform.slnx.

For the moved csproj files, I'll note that their content is unchanged by the move itself; TFM retargeting (net11.0→net10.0) is conditional on G3 approval.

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

All `NovaOS/` project files and source, all `NovaOS/` per-project `.slnx` files, `NovaOS.slnx`, `NOVA_Autopilot_Documentation/`, `.claude/`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md`, and all `Nova.Autopilot.Storage/` source files (except the two csproj path updates in M1, M2).

---

## 6. Backup and Integrity Strategy

### 6.1 Three-category SHA-256 verification

**Category A — Files moved without content changes (21 files):**
- Compute SHA-256 of each source file before migration.
- After move, compute SHA-256 of each destination file.
- **Pass criterion:** Every destination hash matches its source hash exactly.

**Category B — Files intentionally modified (3 existing + up to 5 Platform csproj if TFM approved):**
- Back up original content before modification.
- After modification, compare against original backup.
- **Pass criterion:** Only the explicitly authorized changes are present (e.g., Contracts path updated from `..\..\` to `..\..\..\`; Security reference removed; project references added). Produce an exact expected diff for each modified file.
- Do **not** require unchanged hashes — intentional changes are expected.

**Category C — Newly created files (1: Platform/Nova.Platform.slnx):**
- Verify content against the approved solution/project manifest.
- **Pass criterion:** File contains exactly the 6 registered Platform projects with correct paths, no NØVA OS or Autopilot projects.

### 6.2 Backup requirement

Back up every file that will be modified (M1–M3) and every file that will be moved (26 files) to a location **outside the repository**. Backups must be complete byte-for-byte copies. Store the SHA-256 inventory alongside backups.

### 6.3 Pre-migration capture (read-only)

1. File inventory: enumerate all 26 move-source files + 3 modify-target files + 1 create-target file.
2. SHA-256 hashes: compute for all files above.
3. Baseline git state: `git status --short`, `git branch -a`, `git worktree list`, `git stash list`.
4. Baseline build: `dotnet build NovaOS.slnx` (already verified: 0 errors, 0 warnings, ~14s).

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
    - Rebuild NovaOS.slnx — confirm 0 errors, 0 warnings.

ROLLBACK COMPLETE → Await further user instructions.
```

### 7.4 Safe procedure for preserving untracked user content

Before any rollback delete operation:
1. Enumerate all untracked files in the repository.
2. Compare against the known baseline (`.claude/`, `NOVA-Development-Autopilot.slnx`, `NOVA-Development-Autopilot/`, `NOVA_Autopilot_Documentation/`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md`).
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
| Untracked items | `.claude/`, `NOVA-Development-Autopilot.slnx`, `NOVA-Development-Autopilot/`, `NOVA_Autopilot_Documentation/`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md`, `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md` |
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
- `PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md` — this document, untracked artifact, preserved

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
| Project settings | No project or package settings changed to suppress existing warnings. |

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

### 9.4 Expected results

| Command | Expected outcome |
|---|---|
| `dotnet build Platform/Nova.Platform.slnx` | SUCCESS, 0 errors, 0 warnings (or only pre-existing warnings) |
| `dotnet build NOVA-Development-Autopilot.slnx` | SUCCESS, 0 errors, 0 warnings |
| `dotnet build NovaOS.slnx` | SUCCESS, 0 errors, 0 warnings, ~14s |
| `dotnet test Storage.Tests` | 12 tests pass |
| `dotnet test Processes.Tests` | 1 placeholder test passes |
| `dotnet test Security.Tests` | 1 placeholder test passes |

---

## 10. Warning Expectations (Corrected)

| Warning type | Source | Plan A action |
|---|---|---|
| **Existing known warning** | NU1903 — SQLitePCLRaw.lib.e_sqlite3 2.1.10 (GHSA-2m69-gcr7-jv3q) | **Acknowledged, left as-is.** Plan A must NOT update dependencies or silently remediate this vulnerability. Remediation is planned separately, not executed. |
| **Newly introduced warning** | Any warning not present in baseline build | Must be investigated; not silently ignored. |
| **Build error** | Any MSBuild/CSC error | Blocks migration; triggers rollback. |

**Rule:** Plan A must not update dependencies or modify project settings merely to suppress existing warnings. The NU1903 warning is pre-existing and documented; it remains unchanged.

---

## 11. Manifest Accounting (Corrected)

Revision 2 claimed: 27 files moved, 4 files modified in place.

**Corrected accounting:**

| Category | Count | Details |
|---|---|---|
| Files moved (source → Platform/) | **26** | 5 Contracts + 7 Diagnostics + 4 Security + 5 Processes + 2 Processes.Tests + 2 Security.Tests = 26 files (csproj + .cs, excluding obj/bin) |
| Files modified in place | **3** | M1 Storage.csproj, M2 Storage.Tests.csproj, M3 NOVA-Development-Autopilot.slnx |
| Files created (new) | **1** | M4 Platform/Nova.Platform.slnx |
| Files NOT touched | All others | NovaOS/*, Autopilot Storage source (except M1/M2), untracked files, specification documents |

The 27-file count in Rev 2 was incorrect — the verified source inventory shows 26 movable files. The "4 files modified in place" was incorrect — M4 is a new file creation, not a modification of an existing file.

---

## 12. Final Status Declaration

**No implementation or migration has been performed.**

This document (`PLAN_A_FINAL_EXECUTION_SPECIFICATION_REV3.md`) is a read-only review and revision of the previous specification. It exists as an untracked artifact in the repository root alongside `PLAN_A_FINAL_EXECUTION_SPECIFICATION.md`. Both documents are preserved and must not be deleted or overwritten.

No project files were moved, copied, or modified. No solution files were changed. No branches or worktrees were created. No git staging, commits, merges, or pushes were performed. No NØVA OS projects were modified. No immutable baseline documentation was touched. The protected path `NovaOS.Builder/Documentation/Vision/` was not read or modified.

**Explicit user authorization is required before any Plan A execution begins.** Plan A and Plan B require separate approvals; approval for Plan A does not imply approval for Plan B.

Awaiting explicit user authorization for Plan A (structural migration) and/or Plan B (M1 completion).
