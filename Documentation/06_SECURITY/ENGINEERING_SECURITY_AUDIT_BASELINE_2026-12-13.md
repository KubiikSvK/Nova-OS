# NØVA OS Builder – Engineering & Security Audit Report

Date: 2026-12-13
Scope: Full project (excludes `NovaOS.Builder/Documentation/Vision/`)

## 1. Project snapshot

- Solution: `NovaOS.sln` with `NovaOS.Builder` (WinUI 3, net10.0-windows10.0.26100.0) and `NovaOS.Shared.Contracts`.
- Tests: `NovaOS.Builder.Tests` (35 tests, all passing).
- CI: `.github/workflows/windows-ci.yml` (restore/build/test/upload).
- Localization: en-US / cs-CZ / sk-SK via `.resw`.
- Fido v1.72 pinned commit `266084e3765ab8bf96767bd55c51b0ee70934551`.

## 2. Dependencies (NuGet)

`dotnet list package --outdated` (builder): no updates available.
`dotnet list package --vulnerable` (builder): no vulnerable packages.
Tests: outdated `Microsoft.NET.Test.Sdk 17.11.1→18.13.0`, `Moq 4.20.72→4.21.0`, `MSTest 3.6.1→4.5.3` (MINOR/MAJOR – approval requested before upgrade).

No CVEs detected. Supply-chain risk: Fido.ps1 integrity verified via SHA-256 (LF-normalized) before every run; `.gitattributes` enforces `*.ps1 text eol=lf`.

## 3. Build

- Release build with `-p:PublishTrimmed=false`: success, 0 warnings, 0 errors.
- NETSDK1102 known blocker when using `dotnet run` with trimmed publishing; documented, not masked.
- `FidoProvider.cs.tmp` leftover file present – should be removed (LOW).

## 4. Security findings

### Fido / PowerShell
- Process launched with `ProcessStartInfo.ArgumentList` (safe, no shell injection) – PASS.
- SHA-256 integrity verification before every run via `IFidoIntegrityVerifier` – PASS.
- TOCTOU: file verified, then executed by `powershell.exe`; mitigated by best-effort hash + `.gitattributes` LF enforcement; stronger guarantee would require embedded/signed script (MEDIUM, documented).
- Exit code 3 mapped to network/server retrieval failure – PASS.

### ISO / files
- HTTP download uses temp file + atomic move with `overwrite: false` + TOCTOU conflict check – PASS.
- Content-Length mismatch cleans up temp file – PASS.
- Cancellation propagates through all async I/O – PASS.
- Destination path validation: `WindowsIsoDownloadService.TryValidateDestination` now validates destination directory and ISO filename before any filesystem/network operation. Rejects separators, traversal (`..`), rooted paths, invalid filename chars, missing/wrong `.iso` extension, and verifies normalized absolute final path stays inside destination directory. Returns clear `InvalidInput` status. No silent rewrite of invalid input. – FIXED (Phase 1).

### Network
- Named HttpClient `WindowsIsoDownload` with `Timeout.InfiniteTimeSpan`; cancellation via token – PASS.
- HTTPS enforced by Fido-resolved URLs (Microsoft CDN) – PASS.
- No certificate pinning (acceptable for public CDN) – INFORMATIONAL.

### Config/data
- `ProjectService.SaveCurrentAsync()` logs only `ex.Message` (no stack trace); directory created in constructor but not re-ensured before write – LOW (recommend logging improvement).

## 5. Architecture / code quality

- MVVM + DI properly structured. `ViewModelLocator` registers all services.
- `WindowsSourcePage.xaml` previously had duplicate error display (StatusMessage + Error) – FIXED.
- Layout optimized for standard window size (padding/spacing reduced).
- No hardcoded user-facing strings in ViewModels (localized via `ILocalizationService`).
- `WindowsSourceViewModel` and `WindowsDownloadViewModel` separation maintained.

## 6. Tests

- 35 tests, all passing.
- Coverage: Fido integrity, cancellation, real file hash match/mismatch, missing file, blank path, oversized file, existing Fido behavior, ISO download success/conflict/invalid url/http error/cancellation/progress, ISO destination path validation (empty, separators, traversal, rooted, bad chars, wrong extension, invalid dir, no network call).
- Remaining recommended additions: network failure simulation, concurrent download guard (MEDIUM priority).

## 7. Graphify

- Knowledge graph not yet generated for this project. Run `/graphify` to build.

## 8. Known limitations

- Runtime app launch blocked by `REGDB_E_CLASSNOTREG` (Windows App Runtime registration) in this environment – not a code defect.
- `dotnet run` blocked by NETSDK1102 (trimmed publishing) – documented.
- No automated UI layout verification possible without running app.

## 9. Changed files summary

- `NovaOS.Builder/Views/WindowsSourcePage.xaml` – layout optimization, Scale fix, duplicate error removal.
- `NovaOS.Builder/ViewModels/WindowsDownloadViewModel.cs` – duplicate error fix, StatusMessage cleared on failure.
- `NovaOS.Builder/Strings/{en-US,cs-CZ,sk-SK}/Resources.resw` – added `LabelIsoPathHint`, `DownloadManagerTitle`.
- `NovaOS.Builder/Services/FidoProvider.cs`, `WindowsIsoDownloadService.cs`, `IFidoIntegrityVerifier.cs`, `DefaultFidoIntegrityVerifier.cs` – integrity verification.
- `.github/workflows/windows-ci.yml`, `.gitattributes`, `Documentation/DEVELOPMENT_WORKFLOW.md`, `CLAUDE.md`.

## 10. Final verification

```
dotnet build NovaOS.Builder/NovaOS.Builder.csproj -c Release -p:PublishTrimmed=false
# Result: success, 0 warnings, 0 errors

dotnet test NovaOS.Builder.Tests
# Result: 35 passed, 0 failed

dotnet list package --vulnerable
# Result: no vulnerable packages

git diff --check
# Result: no whitespace errors (LF→CRLF notices on Windows only)
```

No commits or pushes performed.
Protected path `NovaOS.Builder/Documentation/Vision/` not accessed.
