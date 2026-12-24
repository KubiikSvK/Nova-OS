---
name: architecture-alignment-proposal
description: Executive proposal for NØVA OS architecture alignment across Builder, Control Center, and Welcome per directive f31e.
status: draft
owner: Claude Code
created: 2026-12-18
last_updated: 2026-12-18
scope: Architecture alignment and shared services design across NovaOS.Builder, NovaOS.Welcome, NovaOS.ControlCenter, NovaOS.Shared.Contracts
source_of_truth: NovaOS.slnx; NovaOS.Builder/NovaOS.Builder.csproj; NovaOS.Welcome/NovaOS.Welcome.csproj; NovaOS.ControlCenter/NovaOS.ControlCenter.csproj; NovaOS.Shared.Contracts/NovaOS.Shared.Contracts.csproj; NovaOS.Builder/ViewModelLocator.cs; git commit 67548e9
expires_or_review_by: 2027-01-18
---

# Architecture Alignment Proposal — NØVA OS Ecosystem

**Directive:** f31e "NØVA OS – Architecture Alignment & Shared Services Design" (analysis-and-planning only; no implementation).
**Status:** Draft — awaiting owner approval. No source, project, test, or canonical documentation outside `Documentation/WORK/` has been or will be modified.

## 1. Executive Summary

The NØVA OS ecosystem consists of three WinUI 3 desktop applications (Builder, Control Center, Welcome) plus a shared contracts library. Each app currently duplicates genuinely common functionality (configuration persistence, system information, navigation, localization, project data) in its own `Services/` folder. Meanwhile, Builder alone owns the Windows ISO creation pipeline, but its architecture has gaps: no `CancellationToken` propagation into `BuildAsync`, a hardcoded `oscdimg.exe` path, shell-concatenated PowerShell commands, and an unset `Sha256VerifiedAgainstReference` flag.

This proposal establishes two confirmed architectural decisions (A and B), defines the target architecture, and scopes five mutually consistent proposal documents. All findings are evidence-backed with file paths, types, projects, discrepancy explanations, and confidence levels (Verified / Likely / Unverified).

## 2. Confirmed Architectural Decisions (Authoritative)

### Decision A — Windows ISO creation is a full core Builder feature

Windows ISO creation is a core Builder capability, defined as an 11-step pipeline:

1. Download Windows ISO source
2. Validate (SHA-256 against reference)
3. Inspect image (editions/indexes/architecture)
4. Select edition/image index
5. Prepare workspace
6. Mount WIM image offline
7. Offline servicing (apply Nova profile)
8. Apply configuration (Welcome/Control Center provisioning)
9. Commit & cleanup (unmount image)
10. Rebuild output ISO (oscdimg)
11. Validate output + build report

Evidence: `NovaOS.Builder/ViewModels/BuildIsoViewModel.cs` `BuildAsync()` performs mount → robocopy → DISM mount → `ApplyProfileOfflineAsync` → `ProvisionNovaComponentsAsync` → DISM unmount/commit → `oscdimg.exe` → SHA-256 → manifest record → `SaveCurrentAsync`.

### Decision B — Shared functionality lives in shared libraries; app-specific stays per-app

- Each app keeps its own UI, ViewModels, and app-specific services.
- Genuinely common functionality (interfaces + data structures + shared implementations) lives in shared libraries rather than duplicated per app.
- `Shared.Contracts` holds common interfaces and data structures.
- Do not force app-specific functionality into shared libs; no unnecessary dependencies or circular references.

Evidence: `NovaOS.Welcome/Services/ConfigurationService.cs`, `NovaOS.ControlCenter/Services/ConfigurationService.cs`, and `NovaOS.Builder/Services/ConfigurationService.cs` are byte-identical implementations (modulo model namespace `using`). Same for `SystemInfoService.cs` across all three apps.

## 3. Current Architecture Assessment

### Solution structure (Verified)

`NovaOS.slnx` references exactly 4 projects, no test projects:

| Project | Type | Target | Project references |
|---|---|---|---|
| `NovaOS.Shared.Contracts` | Class Library | net10.0 | none |
| `NovaOS.Builder` | WinExe (WinUI 3) | net10.0-windows10.0.26100.0 | Shared.Contracts |
| `NovaOS.Welcome` | WinExe (WinUI 3) | net10.0-windows10.0.26100.0 | Shared.Contracts ONLY |
| `NovaOS.ControlCenter` | WinExe (WinUI 3) | net10.0-windows10.0.26100.0 | Shared.Contracts ONLY |

Evidence: `NovaOS.slnx`; each `.csproj`. Notably, Welcome and Control Center reference `Shared.Contracts` only — despite documentation claiming a shared service layer, no Builder project reference exists, so shared services cannot flow from Builder to the other apps today.

### Duplicated service surface (Verified)

Identical implementations exist in all three apps:

- `ConfigurationService.cs` — atomic JSON persistence (`nova-config.json`, temp + `File.Replace` + `.bak`), `SchemaVersion=1`, `NovaProfile` enum validation with `Gaming` fallback, `Debug.WriteLine` logging only.
  - `NovaOS.Builder/Services/ConfigurationService.cs`
  - `NovaOS.Welcome/Services/ConfigurationService.cs`
  - `NovaOS.ControlCenter/Services/ConfigurationService.cs`
- `SystemInfoService.cs` — host info via registry, WMI/CIM PowerShell invocations, `GlobalMemoryStatusEx`, `DriveInfo`.
  - `NovaOS.Builder/Services/SystemInfoService.cs`
  - `NovaOS.Welcome/Services/SystemInfoService.cs`
  - `NovaOS.ControlCenter/Services/SystemInfoService.cs`

Each app also has its own `IConfigurationService`, `ISystemInfoService`, `INavigationService`, `IProjectDataService`, `IProjectService`, `ILocalizationService`, `NavigationRoute`, `ProjectService` — interface + implementation pairs duplicated per app.

### DI registration (Verified)

`NovaOS.Builder/ViewModelLocator.cs` registers all Builder services and ViewModels as singletons/transients in a static constructor, including `IWindowsImageInspector`, `IWindowsIsoDownloadService`, `IFidoProvider`, `IFidoProcessRunner`, `IFidoIntegrityVerifier`, named `HttpClient` "WindowsIsoDownload" (`Timeout.InfiniteTimeSpan`), and ViewModels (`DashboardViewModel`, `WindowsSourceViewModel`, `BuildConfigurationViewModel`, `BuildIsoViewModel`, `SettingsViewModel`, `MainViewModel`, `WindowsDownloadViewModel`).

Welcome and Control Center have no equivalent DI composition root that consumes shared services; they register locally.

### Contracts library (Verified)

`NovaOS.Shared.Contracts/WindowsSourceModels.cs` defines `WindowsImageIndexInfo` and `WindowsSourceSelection` (namespace `NovaOS.Shared.Contracts`). The `.csproj` is a plain `net10.0` library with no package references and no source-generation setup. `NovaOS.Builder/Services/IWindowsImageInspector.cs` comments "`WindowsImageIndexInfo is now defined in NovaOS.Shared.Contracts`" — this is now accurate (the type exists there), though historically it may not have been.

`NovaOS.Shared.Contracts` is NOT referenced by Welcome/Control Center for any shared service interfaces — only data models flow through it today.

## 4. Target Architecture

### Layering

```
Presentation (per app)
  ├── Views / ViewModels (MVVM, per app)
  └── App-specific services (per app)

Shared.Contracts
  ├── Common interfaces (IConfigurationService, ISystemInfoService, INavigationService, ...)
  ├── Common data structures (NovaConfiguration, WindowsSourceSelection, WindowsImageIndexInfo, HostSystemInfo, ...)
  └── Source-gen JsonSerializerContext per consumer (where needed)

Shared.Services (new, optional phase)
  ├── Shared implementations of common services
  └── Referenced by Builder, Welcome, ControlCenter (no cycles)
```

### Dependency rules

- `Shared.Contracts` depends on nothing (no NuGet, no project refs).
- `Shared.Services` (if introduced) depends only on `Shared.Contracts`.
- Each app depends on `Shared.Contracts` (+ `Shared.Services` if introduced) and its own app-specific services.
- No app references another app. No cycles.
- Builder keeps ISO pipeline (`BuildIsoViewModel`, `WindowsImageInspector`, `WindowsIsoDownloadService`, Fido integration) — app-specific, not shared.

## 5. Key Decisions

| # | Decision | Rationale | Confidence |
|---|---|---|---|
| D1 | Move common interfaces + data structures into `Shared.Contracts` | Already partially there (`WindowsImageIndexInfo`, `WindowsSourceSelection`); extends to `IConfigurationService`, `ISystemInfoService`, `HostSystemInfo`, etc. | Verified |
| D2 | Do NOT move app-specific services (ISO build, Fido, download) into shared libs | Decision B: app-specific stays per app; avoids coupling Welcome/ControlCenter to Builder-only concerns | Verified |
| D3 | Keep per-app DI registration; add shared service registrations where interfaces are shared | Minimizes churn; each app composes its own ViewModels | Verified |
| D4 | ISO pipeline remains Builder-owned (Decision A) | Builder is the only app with `BuildIsoViewModel`, `WindowsImageInspector`, `oscdimg` invocation | Verified |
| D5 | No source/project/test changes until owner approves proposals | Read-only analysis task per f31e | Verified |

## 6. Risks and Trade-offs

| Risk | Impact | Mitigation | Confidence |
|---|---|---|---|
| Circular dependencies if Welcome/ControlCenter reference Builder for shared services | High | Keep shared services in a separate `Shared.Services` depending only on `Shared.Contracts`; no app-to-app references | Likely |
| `Shared.Contracts` currently has no source-gen setup; per-app `JsonSerializerContext` exists in Builder (`NovaConfigurationJsonContext`, `BuildProjectJsonContext`) | Medium | Add source-gen to contracts or keep per-app contexts; align naming | Likely |
| WinRT `Windows.Storage.ApplicationData` usage in `ConfigurationService` blocks moving it to a plain net10.0 shared lib | High | Abstract folder access behind an interface or keep config service per-app until abstraction added | Verified (`ConfigurationService` uses `Windows.Storage.ApplicationData.Current.LocalFolder.Path`) |
| `SystemInfoService` uses P/Invoke + registry + PowerShell; app-specific model namespaces differ (`NovaOS.Builder.Models` vs `NovaOS.Welcome.Models` vs `NovaOS.ControlCenter.Models`) | Medium | Move `HostSystemInfo`/`DriveInfoModel` to contracts; make `SystemInfoService` model-agnostic | Verified (using directives differ per app) |
| Documentation claims image inspection + ISO build pipelines are "implemented" for Control Center/Welcome, but those apps lack Builder references and ISO code | High | Correct docs to match code; align PROJECT_STATUS files | Verified (docs vs code mismatch) |

## 7. Open Questions

1. Should shared service *implementations* live in `Shared.Contracts` or a new `Shared.Services` project? (Contracts currently has zero package refs; adding implementations there may blur interface/implementation boundaries.)
2. How to abstract WinRT `ApplicationData` so `ConfigurationService` can be shared without WinUI dependencies?
3. Should `NovaConfigurationJsonContext` / `BuildProjectJsonContext` source-gen move to contracts or remain per-app?
4. What is the desired ownership model for `HostSystemInfo` / `DriveInfoModel` model types — contracts or per-app models with mapping?
5. Approval required before any canonical documentation or code change.

## 8. Related Proposal Documents

All five documents are mutually consistent and must be read together:

1. `Documentation/WORK/ARCHITECTURE_ALIGNMENT_PROPOSAL.md` — this document (executive summary, decisions, target architecture).
2. `Documentation/WORK/SHARED_LIBRARIES_PROPOSAL.md` — library structure, component inventory, dependency graph, project reference recommendations.
3. `Documentation/WORK/ISO_BUILDER_TARGET_ARCHITECTURE.md` — complete 11-step ISO pipeline, service boundaries, async/cancellation, error recovery, security requirements, testing strategy.
4. `Documentation/WORK/ARCHITECTURE_MIGRATION_PLAN.md` — phases, affected components, dependency changes, implementation order, tests, risks/rollback.
5. `Documentation/WORK/ARCHITECTURE_GAP_ANALYSIS.md` — doc-vs-code discrepancies, missing implementations, duplication, inconsistencies, security gaps, unverified assumptions (with evidence).

## 9. Confirmations (Read-Only Task Boundaries)

- No source code modified. No project (.csproj) or solution (.slnx) files modified. No tests added or changed.
- No canonical documentation outside `Documentation/WORK/` edited.
- No git operations performed (no commit, push, reset, checkout, clean, revert).
- No implementation begun; this is analysis and planning only.
- All evidence drawn from direct file reads and git status; confidence levels assigned per finding.
