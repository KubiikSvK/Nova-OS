---
name: iso-builder-target-architecture
description: Target architecture for the Builder Windows ISO creation pipeline: 11-step pipeline, service boundaries, async/cancellation, error recovery, security, testing.
status: draft
owner: Claude Code
created: 2026-12-18
last_updated: 2026-12-18
scope: NovaOS.Builder ISO build pipeline (BuildIsoViewModel, WindowsImageInspector, WindowsIsoDownloadService, Fido integration, oscdimg, DISM)
source_of_truth: NovaOS.Builder/ViewModels/BuildIsoViewModel.cs; NovaOS.Builder/Services/WindowsImageInspector.cs; NovaOS.Builder/Services/WindowsIsoDownloadService.cs; NovaOS.Builder/ViewModelLocator.cs; NovaOS.Builder/NovaOS.Builder.csproj; Documentation/06_SECURITY/SECURITY_BASELINE.md
expires_or_review_by: 2027-01-18
---

# ISO Builder Target Architecture — NØVA OS Builder

**Directive:** f31e (analysis-and-planning only; no implementation).
**Confirmed Decision A:** Windows ISO creation is a full core Builder feature with an 11-step pipeline.
**Status:** Draft — awaiting owner approval.

## 1. The 11-Step ISO Creation Pipeline (Target)

| Step | Name | Responsibility | Current implementation evidence |
|---|---|---|---|
| 1 | Download | Fetch Windows ISO source from URL | `WindowsIsoDownloadService.DownloadAsync` (`NovaOS.Builder/Services/WindowsIsoDownloadService.cs`) |
| 2 | Validate | SHA-256 checksum vs reference; path traversal + destination validation | `WindowsIsoDownloadService` validation + `TryValidateDestination` |
| 3 | Inspect | Mount ISO, enumerate WIM indexes/editions/architectures | `WindowsImageInspector.InspectAsync` (`NovaOS.Builder/Services/WindowsImageInspector.cs`) |
| 4 | Select edition | Choose image index; populate `WindowsSourceSelection.SelectedImageIndex` | `WindowsSourceViewModel` / `BuildConfigurationViewModel` |
| 5 | Prepare workspace | Create temp work dir; robocopy ISO contents | `BuildIsoViewModel.BuildAsync` (mount → robocopy → dismount) |
| 6 | Mount image | DISM `/Mount-Image /Index:N` to offline mount point | `BuildIsoViewModel.BuildAsync` |
| 7 | Offline servicing | Apply Nova profile offline (`NovaProfile.txt` marker) | `ApplyProfileOfflineAsync` in `BuildIsoViewModel` |
| 8 | Apply configuration | Provision Welcome/Control Center MSIX into image | `ProvisionNovaComponentsAsync` in `BuildIsoViewModel` |
| 9 | Commit & cleanup | DISM `/Unmount-Image /Commit`; delete work dir | `BuildIsoViewModel.BuildAsync` finally/catch |
| 10 | Rebuild ISO | `oscdimg.exe` to produce output ISO | `BuildIsoViewModel.BuildAsync` (hardcoded oscdimg path) |
| 11 | Validate output + report | SHA-256 of output; `BuildManifest` record to `project.History`; `SaveCurrentAsync` | `BuildIsoViewModel.BuildAsync` |

Evidence: `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs` `BuildAsync()` performs mount → robocopy → DISM mount → `ApplyProfileOfflineAsync` → `ProvisionNovaComponentsAsync` → DISM unmount/commit → `oscdimg.exe` → SHA-256 → manifest record → `SaveCurrentAsync`. Confidence: Verified.

## 2. Current Assessment — Builder ISO Pipeline

### Strengths (Verified)

- `WindowsIsoDownloadService.DownloadAsync`: URL validation (absolute http/https only), destination existence check, `TryValidateDestination` (path traversal/rooted/invalid-char/redundant-extension/.iso-extension checks, `Path.GetFullPath` containment), temp file (`.novaos.tmp-{guid}`), byte-count vs `Content-Length` verification, final TOCTOU conflict check, `File.Move(overwrite:false)`, `CancellationToken` propagated through `GetAsync`/`ReadAsStreamAsync`/`FlushAsync`, `IProgress<WindowsIsoDownloadProgress>`, named `HttpClient` "WindowsIsoDownload", exception mapping to `WindowsIsoDownloadStatus`.
  - File: `NovaOS.Builder/Services/WindowsIsoDownloadService.cs`
  - Confidence: Verified.
- `WindowsImageInspector`: SHA-256 hash with `CancellationToken`; ISO mount via PowerShell `Mount-DiskImage`/`Get-Volume`/`Dismount-DiskImage`; DISM `/Get-ImageInfo` per index; edition/index discovery; architecture normalization (9/amd64/x64→x64, 12/arm64→ARM64, 0/x86→x86); elevated PowerShell (`Verb=runas`, `UseShellExecute=true`, argument list via script file); 10-min timeout + linked `CancellationTokenSource`; temp work dir cleanup in `finally`.
  - File: `NovaOS.Builder/Services/WindowsImageInspector.cs`
  - Confidence: Verified.
- `BuildIsoViewModel.BuildAsync`: end-to-end pipeline implemented; manifest recorded to `project.History`; `SaveCurrentAsync`; workDir cleanup in `finally`; catch attempts `DismountAsync`.
  - File: `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs`
  - Confidence: Verified.

### Gaps and Defects (Verified / Likely)

| # | Gap | Evidence | Confidence |
|---|---|---|---|
| G1 | `BuildAsync` has no `CancellationToken` parameter | `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs` — `BuildAsync()` signature lacks `CancellationToken`; long-running mount/servicing/oscdimg cannot be cancelled | Verified |
| G2 | `oscdimg.exe` path hardcoded | `BuildIsoViewModel.cs` — `C:\Program Files (x86)\Windows Kits\10\Assessment and Deployment Kit\Deployment Tools\amd64\Oscdimg\oscdimg.exe`; not configurable, no fallback for other ADK versions/arches | Verified |
| G3 | `RunPowerShellAsync` uses shell-concatenated command string | `BuildIsoViewModel.cs` — violates security baseline argument-list requirement | Verified |
| G4 | `Sha256VerifiedAgainstReference` never set to `true` (always false) | `WindowsImageInspector.cs` — property exists but never assigned true | Verified |
| G5 | No elevation handling for DISM mount | `BuildIsoViewModel.cs` — DISM mount requires elevation; only `RunElevatedPowerShellAsync` handles elevation, not DISM | Likely |
| G6 | `WindowsImageInspector` comment says `WindowsImageIndexInfo` moved to contracts "but it wasn't" — now accurate | `IWindowsImageInspector.cs:27` comment vs `WindowsSourceModels.cs` (type exists there) | Verified (type now present; comment historically stale) |
| G7 | No input validation on ISO source path before mount | `WindowsImageInspector.InspectAsync` takes `isoOrWimPath`; no traversal/rooted validation visible | Likely |
| G8 | Error recovery/cleanup incomplete on DISM commit failure | `BuildIsoViewModel` catch attempts `DismountAsync`; no retry/rollback for partial servicing | Likely |

## 3. Service Boundaries

### BuildIsoViewModel (orchestrator, Builder-only)

- Owns pipeline orchestration (steps 1–11).
- Coordinates `WindowsIsoDownloadService`, `WindowsImageInspector`, DISM, oscdimg.
- Persists `BuildManifest` to `project.History`; calls `SaveCurrentAsync`.
- No `CancellationToken` propagation today (gap G1).

### WindowsIsoDownloadService (Builder-only)

- Download with validation, temp file, checksum verification, cancellation, progress.
- Named `HttpClient` "WindowsIsoDownload" (`Timeout.InfiniteTimeSpan`).

### WindowsImageInspector (Builder-only)

- Inspect ISO/WIM: SHA-256, mount/dismount via PowerShell, DISM `/Get-ImageInfo`, architecture normalization, edition discovery.
- `IWindowsImageInspector.InspectAsync(string isoOrWimPath, CancellationToken ct = default)`.

### Fido stack (Builder-only)

- `IFidoProvider`, `FidoProvider`, `IFidoProcessRunner` (`DefaultFidoProcessRunner`), `IFidoIntegrityVerifier` (`DefaultFidoIntegrityVerifier`).
- `FidoOptions.ScriptPath = Assets\Tools\Fido.ps1` (bundled, `CopyToPublishDirectory`).
- Pinned upstream commit `266084e3765ab8bf96767bd55c51b0ee70934551` (Fido v1.72).

### DI registration (Builder only)

`NovaOS.Builder/ViewModelLocator.cs`: all services singleton; ViewModels transient; named `HttpClient` "WindowsIsoDownload".

Confidence: Verified (read `ViewModelLocator.cs` and service files).

## 4. Workflow / Lifecycle (Target)

```
User selects ISO source
    → WindowsIsoDownloadService.DownloadAsync (validate URL, dest; download to .novaos.tmp; verify bytes; move)
    → WindowsImageInspector.InspectAsync (mount ISO; DISM /Get-ImageInfo per index; enumerate editions/architectures)
    → User selects image index/edition (WindowsSourceSelection.SelectedImageIndex)
    → BuildIsoViewModel.BuildAsync:
        mount source ISO (PowerShell Mount-DiskImage, elevated)
        robocopy contents to work dir
        Dismount source ISO
        DISM /Mount-Image /Index:N (offline mount; needs elevation — gap G5)
        ApplyProfileOfflineAsync (write NovaProfile.txt marker)
        ProvisionNovaComponentsAsync (copy Welcome/ControlCenter MSIX into image)
        DISM /Unmount-Image /Commit
        oscdimg.exe output ISO (configurable path — gap G2)
        SHA-256 of output
        BuildManifest record → project.History → SaveCurrentAsync
        finally: delete workDir; catch: attempt DismountAsync
    → Build report presented to user
```

Cancellation: `CancellationToken` should be threaded from `BuildAsync` through all long-running steps (gap G1). Linked `CancellationTokenSource` with 10-min timeout (pattern already used in `WindowsImageInspector`).

## 5. Async / Cancellation Requirements (Target)

- `BuildAsync(CancellationToken ct = default)` — propagate `ct` to all long-running operations (download, mount, DISM, oscdimg, file copies).
- `WindowsImageInspector` already accepts `ct` — reuse pattern.
- `WindowsIsoDownloadService` already propagates `ct` — reuse pattern.
- `RunElevatedPowerShellAsync` uses linked `CancellationTokenSource` + 10-min timeout — extend to DISM/oscdimg invocations.
- Cleanup in `finally`: workDir deletion; attempt DISM `DismountAsync` on failure.
- TOCTOU: re-check destination conflicts immediately before final move (already done in download service).

## 6. Error Recovery / Cleanup (Target)

| Failure point | Recovery action |
|---|---|
| Download failure / checksum mismatch | Delete temp `.novaos.tmp-{guid}`; report `WindowsIsoDownloadStatus`; no partial ISO left |
| Mount failure | No work dir created yet or clean it; report inspection error |
| DISM mount failure | Skip servicing/provisioning; report; no partial image committed |
| Servicing/provisioning failure | Attempt DISM `/Unmount-Image /Discard`; delete workDir |
| Commit failure | Attempt discard; report build failed; no output ISO |
| oscdimg failure | Delete partial output; report; no manifest |
| Output validation failure (SHA mismatch) | Delete output ISO; report; no manifest |
| Any exception | `finally`: delete workDir; `catch`: attempt DismountAsync |

Current code partially implements this (workDir cleanup in finally, catch attempts DismountAsync) but lacks discard-on-failure and retry/rollback for partial servicing (gap G8).

Confidence: Verified for existing cleanup; Likely for missing discard/rollback.

## 7. Security Requirements (Target)

Per `Documentation/06_SECURITY/SECURITY_BASELINE.md` and `ENGINEERING_SECURITY_AUDIT_BASELINE_2026-12-13.md`:

- Do not weaken Defender/Firewall/UAC/SmartScreen/Secure Boot/TPM/anti-cheat.
- Validate all paths (traversal, rooted, invalid chars, redundant extensions, `.iso` extension) — already done in `WindowsIsoDownloadService.TryValidateDestination`.
- Argument-list process invocation (no shell-concatenated command strings) — gap G3 in `BuildIsoViewModel.RunPowerShellAsync`; `WindowsImageInspector.RunElevatedPowerShellAsync` already uses script-file argument list (good pattern).
- Cancellation + cleanup on failure — partially implemented; gaps G1/G8.
- SHA-256 = fingerprint, not authenticity — checksum validates integrity only; do not treat as authenticity guarantee.
- TOCTOU best-effort — final conflict check before move (implemented in download).
- Pin external scripts — `Fido.ps1` bundled with `CopyToPublishDirectory`, pinned upstream commit.
- Elevation: DISM mount and unmount require elevation; handle via `Verb=runas` where needed (gap G5).
- Build success ≠ security audit.

Confidence: Verified for baseline principles; gaps G3/G5 are Verified/Likely as noted.

## 8. Testing Strategy (Target)

### Unit tests (existing, Verified)

`NovaOS.Builder.Tests/NovaOS.Builder.Tests.csproj` (net10.0 Exe; MSTest 3.6.1, Moq 4.20.72, Test.Sdk 17.11.1; linked, not in slnx):

- `WindowsIsoDownloadServiceTests.cs` — 16 test methods: success, destination conflict, invalid URL, HTTP error, cancelled/cleanup, progress reporting, invalid filename variants (empty, slash, backslash, traversal, rooted, bad chars, missing extension), invalid destination dir, no network call on invalid input.
- `FidoProviderTests.cs` — 16 test methods: URL resolution (valid, empty stdout, invalid URL, multiple URLs, non-zero exit, timeout, cancellation, missing script, argument list integrity, ARM64/Slovak), integrity verification (failure, success, invalid hash throws, non-hex throws, real file hash match/mismatch, missing file, blank path, oversized file, cancellation throws).

### Recommended additional tests (proposal)

| Area | Test | Rationale |
|---|---|---|
| `BuildIsoViewModel.BuildAsync` | Cancellation propagates and aborts pipeline | Gap G1 |
| `BuildIsoViewModel` | oscdimg path configurable / not hardcoded | Gap G2 |
| `BuildIsoViewModel` | DISM mount elevation handling | Gap G5 |
| `WindowsImageInspector` | `Sha256VerifiedAgainstReference` set to true on match | Gap G4 |
| `WindowsImageInspector` | Path validation on `isoOrWimPath` input | Gap G7 |
| Error recovery | Discard + cleanup on commit failure | Gap G8 |

Confidence: Verified for existing test files; recommended tests are a proposal.

## 9. Confirmations (Read-Only Task Boundaries)

- No source code, project files, or tests modified. No canonical documentation outside `Documentation/WORK/` edited. No git operations. No implementation.
