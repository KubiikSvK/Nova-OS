---
name: shared-libraries-proposal
description: Proposed shared library structure, component inventory, dependency graph, and project reference recommendations for the NØVA OS ecosystem.
status: draft
owner: Claude Code
created: 2026-12-18
last_updated: 2026-12-18
scope: Shared library structure across NovaOS.Builder, NovaOS.Welcome, NovaOS.ControlCenter, NovaOS.Shared.Contracts (and optional NovaOS.Shared.Services)
source_of_truth: NovaOS.slnx; all four .csproj files; NovaOS.Shared.Contracts/WindowsSourceModels.cs; NovaOS.Builder/ViewModelLocator.cs; duplicated services in Builder/Welcome/ControlCenter Services/ folders
expires_or_review_by: 2027-01-18
---

# Shared Libraries Proposal — NØVA OS Ecosystem

**Directive:** f31e (analysis-and-planning only; no implementation).
**Status:** Draft — awaiting owner approval.

## 1. Purpose

Define the shared library structure that eliminates duplicated functionality across Builder, Control Center, and Welcome, per confirmed Decision B: genuinely common functionality lives in shared libraries; app-specific functionality stays per-app; no unnecessary dependencies or circular references.

## 2. Component Inventory (Evidence-Backed)

### 2.1 Existing shared library: NovaOS.Shared.Contracts

File: `NovaOS.Shared.Contracts/NovaOS.Shared.Contracts.csproj`
- Target: `net10.0`
- Package references: none
- Project references: none
- Source-gen setup: none
- Contents (`WindowsSourceModels.cs`, namespace `NovaOS.Shared.Contracts`):
  - `WindowsImageIndexInfo` (Index, Name, Description, SizeBytes, Edition, Architecture, Version)
  - `WindowsSourceSelection` (IsoPath, Sha256, ChecksumCalculated, ImageInspectionStatus, SourceType, WindowsVersion, Architecture, Edition, Language, SelectedImageIndex, ImageIndexes)

Confidence: Verified.

### 2.2 Duplicated common services (candidates for sharing)

The following implementations are byte-identical across all three apps (modulo model-namespace `using` directives):

| Service | Files (3 copies) | Shared? | Notes |
|---|---|---|---|
| `IConfigurationService` / `ConfigurationService` | Builder/Services/ConfigurationService.cs; Welcome/Services/ConfigurationService.cs; ControlCenter/Services/ConfigurationService.cs | Yes (implementation) | Atomic JSON persistence; uses WinRT `Windows.Storage.ApplicationData` (blocks plain-net10 move without abstraction) |
| `ISystemInfoService` / `SystemInfoService` | Builder/Services/SystemInfoService.cs; Welcome/Services/SystemInfoService.cs; ControlCenter/Services/SystemInfoService.cs | Yes (implementation) | P/Invoke + registry + PowerShell; references per-app `HostSystemInfo`/`DriveInfoModel` models |
| `IConfigurationService` (interface) | Builder, Welcome, ControlCenter | Yes (interface) | Identical signature: `Current`, `Load()`, `Save()`, `Reset()` |
| `ISystemInfoService` (interface) | Builder, Welcome, ControlCenter | Yes (interface) | `GetHostSystemInfo(): HostSystemInfo` |
| `INavigationService` / `NavigationRoute` | Builder, Welcome, ControlCenter | Likely | Navigation surface; needs confirmation of interface parity |
| `IProjectDataService` / `IProjectService` / `ProjectService` | Builder, Welcome, ControlCenter | Likely | Project data surface; needs confirmation |
| `ILocalizationService` | Builder, Welcome, ControlCenter | Likely | Localization over .resw; needs confirmation |

Confidence: Verified for ConfigurationService/SystemInfoService duplication; Likely for navigation/project/localization (interfaces exist in all three apps but not yet diffed for parity).

### 2.3 App-specific services (must NOT be shared)

| Service | File | Reason |
|---|---|---|
| `IWindowsIsoDownloadService` / `WindowsIsoDownloadService` | Builder/Services/WindowsIsoDownloadService.cs | Builder-only ISO download |
| `IWindowsImageInspector` / `WindowsImageInspector` | Builder/Services/WindowsImageInspector.cs | Builder-only image inspection |
| `IFidoProvider` / `FidoProvider` / `IFidoProcessRunner` / `IFidoIntegrityVerifier` | Builder/Services/* | Builder-only Fido hash verification |
| `BuildIsoViewModel` | Builder/ViewModels/BuildIsoViewModel.cs | Builder-only ISO build UI |
| `WindowsDownloadViewModel` | Builder/ViewModels/WindowsDownloadViewModel.cs | Builder-only download UI |

Confidence: Verified (DI registrations in `ViewModelLocator.cs` only reference these in Builder).

### 2.4 Source-generated JsonSerializerContexts

- Builder: `NovaConfigurationJsonContext`, `BuildProjectJsonContext` in `NovaOS.Builder/Models/`
- Welcome / ControlCenter: own contexts (not yet inspected for content)

Confidence: Verified for Builder existence; Unverified for Welcome/ControlCenter content parity.

## 3. Proposed Library Structure

### Option A (Recommended): Shared.Contracts + new Shared.Services

```
NovaOS.Shared.Contracts            (net10.0, no NuGet, no project refs)
  ├── Interfaces: IConfigurationService, ISystemInfoService, INavigationService, ...
  ├── Data: NovaConfiguration, NovaProfile, HostSystemInfo, DriveInfoModel, WindowsSourceSelection, WindowsImageIndexInfo, BuildManifest
  └── (no implementations; no source-gen unless shared contexts needed)

NovaOS.Shared.Services             (net10.0; references Shared.Contracts only)
  ├── ConfigurationService (atomic JSON, abstracted folder access)
  ├── SystemInfoService (P/Invoke + registry + PowerShell, model-agnostic)
  └── NavigationService, ProjectService, ... (as validated)

NovaOS.Builder                     (WinUI 3; refs Shared.Contracts, Shared.Services)
  ├── App-specific: ISO download, image inspection, Fido, BuildIsoViewModel, ...
  └── App-specific ViewModels + DI locator

NovaOS.Welcome                     (WinUI 3; refs Shared.Contracts, Shared.Services)
NovaOS.ControlCenter               (WinUI 3; refs Shared.Contracts, Shared.Services)
```

### Option B (Minimal): Shared.Contracts only

Put interfaces + data + minimal implementations in `Shared.Contracts`; each app keeps its own service implementations but shares interfaces and data models.

Trade-off: `Shared.Contracts` would gain implementation code and potentially WinRT/P/Invoke dependencies, blurring the "contracts only" boundary. Not recommended long-term.

## 4. Dependency Graph (Proposed)

```
NovaOS.Shared.Contracts  (net10.0; no deps)
        ▲
        | references
NovaOS.Shared.Services   (net10.0; refs Shared.Contracts)
        ▲
        | references
+----------------+----------------+----------------+
|                |                |                |
NovaOS.Builder  NovaOS.Welcome NovaOS.ControlCenter
(WinUI 3)        (WinUI 3)        (WinUI 3)
(refs Contracts, (refs Contracts, (refs Contracts,
 Services)      Services)        Services)
```

Rules:
- No app references another app. (Verified today: Welcome/ControlCenter ref Shared.Contracts only, no Builder ref.)
- `Shared.Services` depends only on `Shared.Contracts`.
- `Shared.Contracts` depends on nothing.
- No cycles.

Confidence: Verified for current state; the proposed graph is a design recommendation.

## 5. Project Reference Recommendations

| Project | Current References | Recommended References | Rationale |
|---|---|---|---|
| `NovaOS.Shared.Contracts` | none | none (keep pure contracts) | Zero-deps foundation |
| `NovaOS.Shared.Services` | (new) | Shared.Contracts | Implementation layer above contracts |
| `NovaOS.Builder` | Shared.Contracts | Shared.Contracts + Shared.Services | Builder consumes shared services + owns ISO stack |
| `NovaOS.Welcome` | Shared.Contracts | Shared.Contracts + Shared.Services | Welcome currently lacks Builder ref (correct); add shared services |
| `NovaOS.ControlCenter` | Shared.Contracts | Shared.Contracts + Shared.Services | Same as Welcome |

Note: Do NOT add `NovaOS.Builder` as a reference of Welcome or ControlCenter. Docs currently claim a shared service layer exists, but the csproj files prove it does not. Adding shared services via `Shared.Services` is the correct path.

Confidence: Verified for current csproj references; recommended references are a design proposal.

## 6. Migration Considerations

1. **`HostSystemInfo` / `DriveInfoModel` model types** currently live in per-app `Models/` folders and are referenced by each app's `SystemInfoService`. Move them to `Shared.Contracts` and update all three `using` directives before sharing the service implementation.
2. **WinRT dependency in `ConfigurationService`**: `Windows.Storage.ApplicationData.Current.LocalFolder.Path` is WinUI-bound. Abstract folder access behind an interface (e.g., `IAppFolderProvider`) implemented per-app, injected into shared `ConfigurationService`. Otherwise `ConfigurationService` cannot move to plain `net10.0`.
3. **Source-gen `JsonSerializerContext`**: Builder has `NovaConfigurationJsonContext`, `BuildProjectJsonContext`. Decide whether contexts stay per-app or move to shared; per-app is safer short-term.
4. **DI registration**: each app's locator registers shared-service implementations from `Shared.Services` as singletons; ViewModels remain per-app transient.
5. **No breaking API surface** for app-specific services (ISO, Fido) — untouched by this proposal.

## 7. Risks

| Risk | Impact | Mitigation | Confidence |
|---|---|---|---|
| Circular dependency if Shared.Services references an app | High | Enforce: Shared.Services refs only Shared.Contracts; apps ref Shared.Services | Verified (rule) |
| WinRT `ApplicationData` blocks shared ConfigurationService | High | Abstract folder access; or keep ConfigurationService per-app until abstraction added | Verified |
| Model namespace drift (`NovaOS.Builder.Models.HostSystemInfo` vs `NovaOS.Welcome.Models.HostSystemInfo`) | Medium | Move models to contracts; single definition | Verified |
| Source-gen context duplication across apps | Low | Keep per-app contexts; unify later if beneficial | Likely |

## 8. Confirmations (Read-Only Task Boundaries)

- No source code, project files, or tests modified. No canonical documentation outside `Documentation/WORK/` edited. No git operations. No implementation.
