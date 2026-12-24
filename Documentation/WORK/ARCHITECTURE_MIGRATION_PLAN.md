---
name: architecture-migration-plan
description: Migration plan for NØVA OS architecture alignment: phases, affected components, dependency changes, implementation order, tests, risks/rollback.
status: draft
owner: Claude Code
created: 2026-12-18
last_updated: 2026-12-18
scope: Migration from per-app duplicated services to shared libraries across NovaOS.Builder, NovaOS.Welcome, NovaOS.ControlCenter, NovaOS.Shared.Contracts (+ optional NovaOS.Shared.Services)
source_of_truth: NovaOS.slnx; all four .csproj files; NovaOS.Shared.Contracts/WindowsSourceModels.cs; duplicated services in Builder/Welcome/ControlCenter Services/ folders; NovaOS.Builder/ViewModelLocator.cs
expires_or_review_by: 2027-01-18
---

# Architecture Migration Plan — NØVA OS Ecosystem

**Directive:** f31e (analysis-and-planning only; no implementation).
**Status:** Draft — awaiting owner approval. No source, project, test, or canonical documentation outside `Documentation/WORK/` has been or will be modified.

## 1. Purpose

Define the phased migration from per-app duplicated services (configuration, system info, navigation, project data, localization) to shared libraries, per confirmed Decision B. The ISO pipeline (Decision A) remains Builder-owned and is not migrated.

## 2. Guiding Principles

- No app references another app. (Verified today: Welcome/ControlCenter ref Shared.Contracts only, no Builder ref.)
- `Shared.Contracts` depends on nothing (no NuGet, no project refs).
- `Shared.Services` (if introduced) depends only on `Shared.Contracts`.
- Each app depends on `Shared.Contracts` (+ `Shared.Services`) and its own app-specific services.
- No circular references.
- No implementation until owner approval; this plan is a design artifact only.

## 3. Affected Projects and Components

### 3.1 Projects

| Project | Current refs | Post-migration refs | Change |
|---|---|---|---|
| `NovaOS.Shared.Contracts` | none | none | Unchanged (pure contracts) |
| `NovaOS.Shared.Services` | (new) | Shared.Contracts | New project |
| `NovaOS.Builder` | Shared.Contracts | Shared.Contracts + Shared.Services | Add Shared.Services |
| `NovaOS.Welcome` | Shared.Contracts | Shared.Contracts + Shared.Services | Add Shared.Services |
| `NovaOS.ControlCenter` | Shared.Contracts | Shared.Contracts + Shared.Services | Add Shared.Services |

### 3.2 Components moving to shared

| Component | From | To | Model namespace issue |
|---|---|---|---|
| `IConfigurationService` interface | Builder/Welcome/ControlCenter | Shared.Contracts | None |
| `ConfigurationService` implementation | ×3 apps | Shared.Services | WinRT `ApplicationData` — needs folder abstraction |
| `ISystemInfoService` interface | ×3 apps | Shared.Contracts | None |
| `SystemInfoService` implementation | ×3 apps | Shared.Services | `HostSystemInfo`/`DriveInfoModel` currently per-app `Models/` — move to contracts |
| `INavigationService` interface | ×3 apps | Shared.Contracts | Needs parity check |
| `IProjectDataService` / `IProjectService` interfaces | ×3 apps | Shared.Contracts | Needs parity check |
| `ILocalizationService` interface | ×3 apps | Shared.Contracts | Needs parity check |
| `NovaConfiguration`, `NovaProfile` | Builder/Models | Shared.Contracts | Already referenced by all apps via contracts? Unverified |
| `WindowsSourceSelection`, `WindowsImageIndexInfo` | Builder/Services → already in Shared.Contracts | Shared.Contracts | Already there (Verified) |
| `HostSystemInfo`, `DriveInfoModel` | ×3 app `Models/` folders | Shared.Contracts | Must be single definition before sharing SystemInfoService |

Components NOT moving (Builder-only, per Decision A):
- `IWindowsIsoDownloadService` / `WindowsIsoDownloadService`
- `IWindowsImageInspector` / `WindowsImageInspector`
- `IFidoProvider` / `FidoProvider` / `IFidoProcessRunner` / `IFidoIntegrityVerifier`
- `BuildIsoViewModel` and all Builder ViewModels

## 4. Migration Phases

### Phase 0 — Baseline verification (read-only, no changes)

- Confirm build passes: `dotnet build NovaOS.Builder/NovaOS.Builder.csproj`
- Confirm tests pass: `dotnet test NovaOS.Builder.Tests`
- Confirm no uncommitted changes are lost; preserve all existing uncommitted changes (git safety rule).
- Diff the three `ConfigurationService.cs` and three `SystemInfoService.cs` copies to confirm byte-identity (modulo `using` namespaces).
- Diff `IConfigurationService` / `ISystemInfoService` / `INavigationService` / `ILocalizationService` interfaces across apps for signature parity.

### Phase 1 — Shared contracts: interfaces + data models

1. Create `NovaOS.Shared.Contracts` additions:
   - `IConfigurationService`, `ISystemInfoService`, `INavigationService`, `IProjectDataService`, `IProjectService`, `ILocalizationService` interfaces (move from apps; keep app copies until Phase 3 compiles).
   - `NovaConfiguration`, `NovaProfile`, `HostSystemInfo`, `DriveInfoModel`, `BuildManifest` data models.
   - `IAppFolderProvider` abstraction (folder access for `ConfigurationService`, to break WinRT coupling).
2. Update `NovaOS.Shared.Contracts.csproj` if package references needed for abstractions (keep minimal).
3. Update each app's `using` directives to reference contracts types where applicable (no behavioral change yet).

### Phase 2 — Shared services project

1. Create `NovaOS.Shared.Services` (net10.0, refs Shared.Contracts only).
2. Move `ConfigurationService` implementation here, using `IAppFolderProvider` injected via constructor (app provides WinRT implementation).
3. Move `SystemInfoService` implementation here, using `HostSystemInfo`/`DriveInfoModel` from contracts (model-agnostic).
4. Add `Shared.Services` reference to Builder, Welcome, ControlCenter `.csproj` files.
5. Each app's locator registers shared-service implementations as singletons from `Shared.Services`.

### Phase 3 — Remove per-app duplicates

1. Delete duplicated `ConfigurationService.cs`, `SystemInfoService.cs`, and shared interface files from Welcome and ControlCenter (keep Builder copies until confirmed, then remove from Builder too, referencing shared).
2. Remove per-app `using` directives that pointed to local models now in contracts.
3. Verify each app builds and runs with shared services.

### Phase 4 — Verification and cleanup

1. `dotnet build` all four projects + `NovaOS.Builder.Tests`.
2. `dotnet test NovaOS.Builder.Tests`.
3. Confirm no circular references (build would fail).
4. Confirm Welcome/ControlCenter still do NOT reference Builder.
5. Update PROJECT_STATUS.md files to match actual implemented state (currently they falsely claim image inspection + ISO build pipelines for Control Center/Welcome — see gap analysis).
6. Mark this plan `superseded` or closed after owner approval; do not keep as permanent mirror.

## 5. Implementation Order (Dependency-Safe)

1. `NovaOS.Shared.Contracts` — interfaces + data models (no deps, builds first).
2. `NovaOS.Shared.Services` — implementations (depends on contracts only).
3. `NovaOS.Builder` — add Shared.Services ref; update locator.
4. `NovaOS.Welcome` — add Shared.Services ref; update its composition root.
5. `NovaOS.ControlCenter` — add Shared.Services ref; update its composition root.
6. Remove per-app duplicates last (after all apps compile against shared).

## 6. Required Tests

| Test | Where | Purpose |
|---|---|---|
| Existing `WindowsIsoDownloadServiceTests.cs` (16 methods) | `NovaOS.Builder.Tests` | Regression on download (untouched by migration) |
| Existing `FidoProviderTests.cs` (16 methods) | `NovaOS.Builder.Tests` | Regression on Fido (untouched by migration) |
| Shared `ConfigurationService` atomic write/load/reset | `NovaOS.Shared.Services` (new test project) | Verify persistence behavior unchanged |
| Shared `SystemInfoService` host info | `NovaOS.Shared.Services` (new test project) | Verify P/Invoke + PowerShell behavior unchanged |
| Per-app locator registration | Builder/Welcome/ControlCenter | Verify shared services resolve as singletons |
| Build + test all projects | Solution-level | Confirm no circular refs, no broken references |

Note: `NovaOS.slnx` contains no test projects today; `NovaOS.Builder.Tests` is linked, not in slnx. Consider adding test projects to slnx in a future phase (out of scope for this proposal).

Confidence: Verified for existing test files; test-placement recommendations are a proposal.

## 7. Risks and Rollback

| Risk | Impact | Rollback |
|---|---|---|
| Circular dependency (Shared.Services → app) | High | Build fails immediately; remove offending reference |
| WinRT `ApplicationData` blocks shared ConfigurationService | High | Keep ConfigurationService per-app; only share interfaces in contracts |
| Model namespace drift breaks `SystemInfoService` move | Medium | Keep per-app models; add mapping layer in Shared.Services |
| Welcome/ControlCenter composition roots differ subtly | Medium | Register shared services but keep app-specific overrides where needed |
| Build breaks mid-migration | High | Migrate one app at a time; preserve uncommitted changes; do not commit until build+tests green |

Rollback strategy: since no commits are permitted without authorization, all changes remain uncommitted. To rollback, revert working-tree changes file-by-file (never `git reset --hard`/`checkout` per git safety rules). Preserve all existing uncommitted changes.

## 8. Phase Dependencies

```
Phase 0 (baseline) → Phase 1 (contracts) → Phase 2 (shared services) → Phase 3 (remove duplicates) → Phase 4 (verify)
```

- Phase 1 must complete before Phase 2 (services depend on contracts types).
- Phase 2 must complete before Phase 3 (apps must compile against shared before removing locals).
- Phase 3 per-app can proceed in parallel for Welcome and ControlCenter (independent), then Builder.
- Phase 4 after all apps compile and tests pass.

## 9. Confirmations (Read-Only Task Boundaries)

- No source code, project files, or tests modified. No canonical documentation outside `Documentation/WORK/` edited. No git operations. No implementation.
