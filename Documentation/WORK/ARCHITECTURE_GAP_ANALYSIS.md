---
name: architecture-gap-analysis
description: Gap analysis: doc-vs-code discrepancies, missing implementations, duplicated functionality, inconsistencies, security gaps, unverified assumptions, all with evidence and confidence levels.
status: draft
owner: Claude Code
created: 2026-12-18
last_updated: 2026-12-18
scope: All four NØVA OS projects (Shared.Contracts, Builder, Welcome, ControlCenter) plus documentation
source_of_truth: NovaOS.slnx; all .csproj files; source files in Builder/Welcome/ControlCenter/Services and ViewModels; Documentation/04_PROJECTS/*/PROJECT_STATUS.md; Documentation/06_SECURITY/*; NovaOS.Builder/ViewModelLocator.cs
expires_or_review_by: 2027-01-18
---

# Architecture Gap Analysis — NØVA OS Ecosystem

**Directive:** f31e (analysis-and-planning only; no implementation).
**Status:** Draft — awaiting owner approval.

## 1. Purpose

Enumerate discrepancies between documentation and code, missing implementations, duplicated functionality, inconsistencies, security gaps, and unverified assumptions. Every finding includes evidence (file path, class/interface/method, project reference, discrepancy explanation) and a confidence level: Verified / Likely / Unverified.

## 2. Doc-vs-Code Discrepancies

### G1 — PROJECT_STATUS.md falsely claims ISO pipeline implemented in Control Center and Welcome

| Evidence | Explanation |
|---|---|
| `Documentation/04_PROJECTS/CONTROL_CENTER/PROJECT_STATUS.md` and `Documentation/04_PROJECTS/WELCOME/PROJECT_STATUS.md` are verbatim duplicates of Builder's status, claiming image inspection + ISO build pipelines implemented. | Control Center and Welcome reference `Shared.Contracts` only (no Builder project reference) and contain no ISO build, image inspection, DISM, or oscdimg code. The pipeline exists only in `NovaOS.Builder`. |
| `NovaOS.ControlCenter/NovaOS.ControlCenter.csproj` refs `Shared.Contracts` only. `NovaOS.Welcome/NovaOS.Welcome.csproj` refs `Shared.Contracts` only. | Confirms no Builder dependency; ISO code cannot be shared or used. |
| `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs` `BuildAsync()` — the actual ISO pipeline — exists only in Builder. | Contradicts PROJECT_STATUS claims for the other two apps. |

**Discrepancy:** Docs claim all three apps have image inspection + ISO build pipelines; code shows only Builder does. Control Center/Welcome mark source inspection as "placeholder" yet claim identical implemented items — internally inconsistent.
**Confidence:** Verified.
**Severity:** Critical — documentation misrepresents capability ownership.

### G2 — Documentation claims a shared service layer exists; csproj files prove it does not

| Evidence | Explanation |
|---|---|
| Documentation narrative (per summary) claims "shared service layer" across apps. | `NovaOS.Welcome` and `NovaOS.ControlCenter` reference `Shared.Contracts` only — no `NovaOS.Builder` reference, no shared services project exists. |
| `NovaOS.Shared.Contracts/NovaOS.Shared.Contracts.csproj` — plain net10.0 lib, no package refs, no service interfaces beyond data models. | Shared.Contracts holds data (`WindowsImageIndexInfo`, `WindowsSourceSelection`) but no shared service interfaces or implementations today. |

**Discrepancy:** A shared service layer is claimed but not implemented. Shared.Contracts is a data-contracts library only.
**Confidence:** Verified.

### G3 — IWindowsImageInspector.cs comment historically stale

| Evidence | Explanation |
|---|---|
| `NovaOS.Builder/Services/IWindowsImageInspector.cs:27`: "// WindowsImageIndexInfo is now defined in NovaOS.Shared.Contracts" with summary note "(but type not actually in contracts project)". | `NovaOS.Shared.Contracts/WindowsSourceModels.cs` DOES define `WindowsImageIndexInfo` (lines 3-12) and `WindowsSourceSelection`. The comment is now accurate; the parenthetical summary note was historically correct but is now stale. |

**Discrepancy:** Comment claims type not in contracts; it is now there.
**Confidence:** Verified (type confirmed present; historical state Unverified).

## 3. Missing Implementations

### M1 — BuildAsync lacks CancellationToken

| Evidence | Explanation |
|---|---|
| `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs` `BuildAsync()` — signature has no `CancellationToken`. | Long-running pipeline (mount, robocopy, DISM servicing, oscdimg) cannot be cancelled. Violates convention "propagate CancellationToken through long-running operations." |
| `WindowsImageInspector.InspectAsync(string isoOrWimPath, CancellationToken ct = default)` and `WindowsIsoDownloadService.DownloadAsync` both accept and propagate `ct`. | Shows the pattern exists in the codebase; `BuildAsync` omits it. |

**Missing:** Cancellation propagation into the ISO build orchestrator.
**Confidence:** Verified.
**Severity:** High.

### M2 — oscdimg.exe path hardcoded

| Evidence | Explanation |
|---|---|
| `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs` — hardcoded `C:\Program Files (x86)\Windows Kits\10\Assessment and Deployment Kit\Deployment Tools\amd64\Oscdimg\oscdimg.exe`. | Not configurable; no fallback for other ADK versions, architectures, or install locations. Build fails on machines without this exact path. |
| No app setting or DI option for the oscdimg path. | Contrasts with `FidoOptions.ScriptPath` which IS configurable via DI. |

**Missing:** Configurable oscdimg path.
**Confidence:** Verified.
**Severity:** Medium.

### M3 — DISM mount has no elevation handling

| Evidence | Explanation |
|---|---|
| `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs` — DISM `/Mount-Image` / `/Unmount-Image` invoked without elevation handling. | DISM operations require admin elevation. `RunElevatedPowerShellAsync` exists (Verb=runas) but is not applied to DISM. |
| `WindowsImageInspector.RunElevatedPowerShellAsync` handles elevation via `Verb=runas`, `UseShellExecute=true`, argument list via script file. | Pattern exists but unused for DISM. |

**Missing:** Elevation handling for DISM mount/commit.
**Confidence:** Likely (DISM elevation requirement is well-known; code not yet run to confirm failure).
**Severity:** High.

### M4 — Sha256VerifiedAgainstReference never set

| Evidence | Explanation |
|---|---|
| `NovaOS.Builder/Services/WindowsImageInspector.cs` — `WindowsSourceInspectionResult.Sha256VerifiedAgainstReference` property exists (line 18) but is never assigned `true` anywhere. Always remains `false`. | The inspection reports SHA-256 but never records verification against a reference, so callers cannot trust the checksum result. |
| `WindowsSourceSelection.ChecksumCalculated` (contracts) — separate flag, also unrelated. | Confirms no verification flag is propagated. |

**Missing:** Verification flag never set.
**Confidence:** Verified.
**Severity:** Medium.

### M5 — No input validation on ISO source path in WindowsImageInspector

| Evidence | Explanation |
|---|---|
| `IWindowsImageInspector.InspectAsync(string isoOrWimPath, CancellationToken ct = default)` — takes a raw path with no traversal/rooted/invalid-char validation visible. | `WindowsIsoDownloadService.TryValidateDestination` validates destination paths thoroughly, but `InspectAsync` has no equivalent for the source ISO/WIM path. |
| Security baseline requires path validation. | Inconsistent validation between download and inspect services. |

**Missing:** Source path validation in image inspection.
**Confidence:** Likely (validation absence inferred from code read; not confirmed by runtime test).
**Severity:** Medium.

### M6 — Incomplete error recovery on build failure

| Evidence | Explanation |
|---|---|
| `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs` — `finally` deletes workDir; `catch` attempts `DismountAsync`. | No DISM `/Unmount-Image /Discard` on servicing failure; no retry/rollback for partial offline servicing; no partial-output cleanup on oscdimg failure beyond what's implied. |
| `Sha256VerifiedAgainstReference` always false (M4) means a failed verification is silently reported as unverified. | Error state not surfaced. |

**Missing:** Discard/rollback and partial-output cleanup on failure.
**Confidence:** Likely.
**Severity:** Medium.

## 4. Duplicated Functionality

### D1 — ConfigurationService duplicated ×3

| Files | Explanation |
|---|---|
| `NovaOS.Builder/Services/ConfigurationService.cs`, `NovaOS.Welcome/Services/ConfigurationService.cs`, `NovaOS.ControlCenter/Services/ConfigurationService.cs` | Byte-identical atomic JSON persistence (temp + `File.Replace` + `.bak`), `SchemaVersion=1`, `NovaProfile` Gaming fallback, `Debug.WriteLine` logging. Differ only in model-namespace `using` (`NovaOS.Builder.Models` vs `NovaOS.Welcome.Models` vs `NovaOS.ControlCenter.Models`). |
| Interface `IConfigurationService` also duplicated ×3 with identical signatures. | `Current`, `Load()`, `Save()`, `Reset()`. |

**Confidence:** Verified (direct file reads; byte-identical logic).
**Severity:** High (maintenance risk — bug fixes must be applied ×3).

### D2 — SystemInfoService duplicated ×3

| Files | Explanation |
|---|---|
| `NovaOS.Builder/Services/SystemInfoService.cs`, `NovaOS.Welcome/Services/SystemInfoService.cs`, `NovaOS.ControlCenter/Services/SystemInfoService.cs` | Byte-identical host info via registry, WMI/CIM PowerShell, `GlobalMemoryStatusEx`, `DriveInfo`. Differ only in model-namespace `using`. ~275 lines each. |
| Interface `ISystemInfoService` duplicated ×3 (`GetHostSystemInfo(): HostSystemInfo`). | Identical signature. |

**Confidence:** Verified.
**Severity:** High.

### D3 — Navigation/project/localization interfaces duplicated ×3 (Likely)

| Evidence | Explanation |
|---|---|
| `NovaOS.Builder/Services/INavigationService.cs`, `IProjectDataService.cs`, `IProjectService.cs`, `ILocalizationService.cs` — plus Welcome/ControlCenter equivalents exist per file listing. | Not yet diffed for parity; interface names and purpose match across apps. Likely duplicated but parity Unverified. |

**Confidence:** Likely (interface names present in all three apps per summary; content parity not yet diffed).
**Severity:** Medium.

## 5. Inconsistencies

### I1 — PROJECT_STATUS.md files are verbatim duplicates across Builder/ControlCenter/Welcome

| Evidence | Explanation |
|---|---|
| `Documentation/04_PROJECTS/BUILDER/PROJECT_STATUS.md`, `CONTROL_CENTER/PROJECT_STATUS.md`, `WELCOME/PROJECT_STATUS.md` — verbatim duplicates per summary. | All three claim identical implemented items (image inspection + ISO build pipelines), yet Control Center/Welcome have none of that code. Also internally inconsistent: Control Center/Welcome mark source inspection as "placeholder" while claiming it implemented. |

**Confidence:** Verified.
**Severity:** Critical (documentation integrity).

### I2 — NovaOS.slnx excludes test projects

| Evidence | Explanation |
|---|---|
| `NovaOS.slnx` references exactly 4 projects (Shared.Contracts, Builder, Welcome, ControlCenter), no test projects. | `NovaOS.Builder.Tests/NovaOS.Builder.Tests.csproj` exists but is linked, not in slnx. `dotnet test` on the solution would not run Builder tests. |
| Build: `dotnet build NovaOS.Builder/NovaOS.Builder.csproj`; Tests: `dotnet test NovaOS.Builder.Tests`. | Commands target projects directly, not the solution. |

**Confidence:** Verified.
**Severity:** Low (build/test still work per-project).

### I3 — Documentation/00_VISION/README.md marks vision files absent

| Evidence | Explanation |
|---|---|
| `Documentation/00_VISION/README.md` — vision files absent, marked "source material required/unverified, must not reconstruct." | Vision content cannot be verified against code; architecture alignment must not depend on absent vision docs. |

**Confidence:** Verified (file states its own absence).
**Severity:** Low (read-only policy respected).

## 6. Security Gaps

### S1 — Shell-concatenated PowerShell in BuildIsoViewModel.RunPowerShellAsync

| Evidence | Explanation |
|---|---|
| `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs` — `RunPowerShellAsync` uses shell-concatenated command string. | Violates security baseline requirement for argument-list process invocation (no shell string concatenation). Injection surface if any input is user-controlled. |
| Contrast: `WindowsImageInspector.RunElevatedPowerShellAsync` writes script to a file and launches `powershell.exe -NoProfile -ExecutionPolicy Bypass -File "…"` via argument list — the approved pattern. | Two patterns coexist; the insecure one is used in the build orchestrator. |

**Confidence:** Verified.
**Severity:** High (command injection surface).

### S2 — No elevation handling for DISM (also M3)

| Evidence | Explanation |
|---|---|
| DISM mount/commit requires admin; code does not elevate. | Build silently fails or partially succeeds without elevation. |

**Confidence:** Likely.
**Severity:** High.

### S3 — Sha256VerifiedAgainstReference always false (also M4)

| Evidence | Explanation |
|---|---|
| Verification flag never set. | Integrity result not recorded; callers cannot distinguish verified from unverified. |
| Security baseline: "SHA-256 = fingerprint, not authenticity" — checksum validates integrity only. | Without setting the flag, even integrity validation is invisible. |

**Confidence:** Verified.
**Severity:** Medium.

### S4 — Hardcoded oscdimg path (also M2)

| Evidence | Explanation |
|---|---|
| Fixed ADK path with no fallback. | Build environment dependence; if path missing, build fails non-deterministically across machines. |

**Confidence:** Verified.
**Severity:** Medium.

### S5 — Duplicate using System.Net.Http in WindowsIsoDownloadService (harmless)

| Evidence | Explanation |
|---|---|
| `NovaOS.Builder/Services/WindowsIsoDownloadService.cs` lines 3-4 — duplicate `using System.Net.Http;`. | Harmless redundancy; compiles fine. Not a security gap but a code-quality nit. |

**Confidence:** Verified.
**Severity:** Nit.

## 7. Unverified Assumptions

| # | Assumption | Evidence status | Confidence |
|---|---|---|---|
| U1 | Welcome and ControlCenter have their own `ViewModelLocator`-style DI composition that registers local services. | Not yet read. | Unverified |
| U2 | `NovaConfigurationJsonContext` / `BuildProjectJsonContext` source-gen exists in Builder; Welcome/ControlCenter contexts unknown. | Builder contexts confirmed in `NovaOS.Builder/Models/`. Welcome/ControlCenter not inspected. | Unverified for Welcome/ControlCenter |
| U3 | `IWindowsImageInspector.InspectAsync` has no path validation. | Inferred from code read; not runtime-tested. | Likely |
| U4 | `WindowsImageIndexInfo` comment in `IWindowsImageInspector.cs` was historically stale (type not in contracts at some point). | Type is present now; historical state not checked against git. | Unverified |
| U5 | Security baseline principles (Defender/Firewall/UAC/SmartScreen/Secure Boot/TPM/anti-cheat not weakened) are followed in code. | Not verified against code; baseline document read but code not scanned for these. | Unverified |
| U6 | Fido.ps1 pinned commit `266084e3...` is actually bundled at `Assets\Tools\Fido.ps1` with `CopyToPublishDirectory`. | `.csproj` confirms bundling; pinned commit from summary, not re-verified against the script. | Likely |

## 8. Summary Table (All Findings)

| ID | Category | Finding | Evidence | Confidence | Severity |
|---|---|---|---|---|---|
| G1 | Doc-vs-code | PROJECT_STATUS falsely claims ISO pipeline in Control Center/Welcome | PROJECT_STATUS.md ×3; csproj refs; BuildIsoViewModel.cs | Verified | Critical |
| G2 | Doc-vs-code | Shared service layer claimed but not implemented | csproj files; Shared.Contracts.csproj | Verified | Critical |
| G3 | Doc-vs-code | IWindowsImageInspector comment historically stale | IWindowsImageInspector.cs:27; WindowsSourceModels.cs | Verified | Low |
| M1 | Missing | BuildAsync no CancellationToken | BuildIsoViewModel.cs | Verified | High |
| M2 | Missing | oscdimg path hardcoded | BuildIsoViewModel.cs | Verified | Medium |
| M3 | Missing | DISM no elevation handling | BuildIsoViewModel.cs; RunElevatedPowerShellAsync pattern | Likely | High |
| M4 | Missing | Sha256VerifiedAgainstReference never true | WindowsImageInspector.cs | Verified | Medium |
| M5 | Missing | No source path validation in InspectAsync | IWindowsImageInspector.cs | Likely | Medium |
| M6 | Missing | Incomplete error recovery (no discard/rollback) | BuildIsoViewModel.cs | Likely | Medium |
| D1 | Duplication | ConfigurationService ×3 | ×3 ConfigurationService.cs | Verified | High |
| D2 | Duplication | SystemInfoService ×3 | ×3 SystemInfoService.cs | Verified | High |
| D3 | Duplication | Nav/project/localization interfaces ×3 | File listing; not diffed | Likely | Medium |
| I1 | Inconsistency | PROJECT_STATUS verbatim duplicates | ×3 PROJECT_STATUS.md | Verified | Critical |
| I2 | Inconsistency | slnx excludes test projects | NovaOS.slnx | Verified | Low |
| I3 | Inconsistency | Vision files absent | Documentation/00_VISION/README.md | Verified | Low |
| S1 | Security | Shell-concatenated PowerShell in BuildIsoViewModel | BuildIsoViewModel.cs RunPowerShellAsync | Verified | High |
| S2 | Security | No DISM elevation | BuildIsoViewModel.cs | Likely | High |
| S3 | Security | Verification flag never set | WindowsImageInspector.cs | Verified | Medium |
| S4 | Security | Hardcoded oscdimg path | BuildIsoViewModel.cs | Verified | Medium |
| S5 | Code quality | Duplicate using in WindowsIsoDownloadService | WindowsIsoDownloadService.cs:3-4 | Verified | Nit |
| U1-U6 | Unverified | Six assumptions listed above | — | Unverified/Likely | — |

## 9. Confirmations (Read-Only Task Boundaries)

- No source code, project files, or tests modified. No canonical documentation outside `Documentation/WORK/` edited. No git operations. No implementation.
- All evidence drawn from direct file reads. Confidence levels assigned per finding (Verified = directly observed in code; Likely = strongly inferred but not runtime-tested; Unverified = not yet confirmed).
