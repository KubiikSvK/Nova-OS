# NØVA OS Builder — Redesign 1.0 Phase A: Architecture Audit Report

> Audit-only. No source code, project configuration, or build artifacts were modified.
> Generated from direct inspection of repository state at commit `05b083f`.

---

## A. Current Architecture

### Entry & Lifecycle
- `App.xaml.cs` → `OnLaunched`: restores persisted language from `LocalSettings["AppLanguage"]`, falls back to OS detection (cs/sk/en), calls `IConfigurationService.Load()`, then activates `MainWindow`.
- `MainWindow.xaml` (Mica backdrop, dark theme, TitleBar) hosts `RootFrame` → navigates to `MainPage`.
- `MainPage.xaml`: `NavigationView` (Left pane, 260px) with 4 menu items + Settings. `NavView_Loaded` calls `MainViewModel.InitializeNavigation(ContentFrame)` and selects first item.
- Navigation performed by `NavigationService` (Frame-based) driven by `MainViewModel.NavigateTo(tag)` switch: dashboard/source/config/build/settings.

### MVVM & DI
- CommunityToolkit.Mvvm source generators (`[ObservableProperty]`, `[RelayCommand]`).
- `ViewModelLocator` (static) builds `ServiceProvider`: services as singletons (IProjectDataService, INavigationService, IConfigurationService); ViewModels as transients.
- Views resolve VMs via `ViewModelLocator.GetService<T>()` in constructors.

### Services
- `INavigationService` — Frame navigation.
- `IProjectDataService` — returns static defaults (ProjectStatus, WindowsSourceInfo, BuildConfigInfo) + empty activity collection.
- `IConfigurationService` — JSON persistence to `LocalFolder/nova-config.json`; atomic-ish replace; schema validation; fallback to defaults.

### Models
- `ProjectStatus` (ProjectName="NØVA OS", StatusText="Not configured", TargetBuild, Version).
- `WindowsSourceInfo` (SourcePath="No media selected", ChecksumStatus="Not Verified").
- `BuildConfigInfo` (PresetName, ComponentsSelected=0, TweaksEnabled=0, TelemetryStripped=false, ModernAppsOptimized=false).
- `ActivityItem` (Icon, Description, TimeAgo).
- `NovaConfiguration` (SchemaVersion=1, SelectedProfile default Gaming, IsApplied, LastModified, SettingOverrides dict, HasCustomOverrides).
- `ConfigurationSetting`, `ProfileDefinition`, `SettingState` enum.

### Views/Pages
- DashboardPage, WindowsSourcePage, BuildConfigurationPage, BuildIsoPage, SettingsPage.
- Dashboard: hero banner, 3 status cards, Recent Activity ListView (empty), Next Steps card.
- BuildConfiguration: 3 profile cards (tapped → SelectProfile), disabled ToggleSwitch placeholders, notice banner.
- Settings: disabled toggles, read-only path textboxes, language ComboBox, about card.

### Localization
- `.resw` for cs-CZ/en-US/sk-SK; x:Uid bindings on most text. Language persisted in LocalSettings, applied via PrimaryLanguageOverride (restart required).

### Styling
- `ThemeResources.xaml`: graphite/cosmic purple palette, Exo 2 fonts, NovaCardStyle. Merged in App.xaml.

### Build
- .NET 10, WinUI 3, Windows App SDK 2.7.2, CommunityToolkit.Mvvm 8.4.2, M.E.DI 11.0.1.
- Debug: 0 errors/0 warnings. Release (PublishTrimmed=false): clean. Trimmed Release blocked by NETSDK1102 (MSIX tooling).

---

## B. Existing Functionality

| Area | State |
|---|---|
| App launch & language restore | Implemented |
| Navigation (5 destinations) | Implemented |
| DI container | Implemented |
| Theme & typography | Implemented |
| Localization (3 locales) | Implemented (partial: some x:Uid keys) |
| Profile selection & persistence | Implemented (just hardened) |
| Configuration service | Implemented (atomic save, validation, logging) |
| Dashboard real state | Partial — profile + static defaults only |
| Windows Source page | Placeholder (InfoBar only) |
| Build ISO page | Placeholder |
| Settings | Partial (language works; other toggles disabled) |
| Host/system info | Not implemented |
| Project management (multiple projects) | Not implemented |
| Build history/manifests | Not implemented |
| ISO engine | Not implemented (by scope) |

---

## C. Technical Debt

1. **Navigation model is flat & tag-string based.** `MainViewModel.NavigateTo` uses string switch; no typed routes, no guard/validation, no deep-linking. Redesign 1.0 wants Dashboard/Settings + Build Wizard (4 steps). Current 4 flat items don't map to wizard steps cleanly.
2. **Single global project state.** `IProjectDataService` returns singletons; no concept of multiple independent build projects, save/resume, or project identity. `ProjectStatus` is a static POCO.
3. **No project persistence layer.** Only `NovaConfiguration` persists; source selection, edition, output path, build history are not persisted at all.
4. **ViewModels resolve services via static locator** in view constructors — testability poor; no constructor injection into views.
5. **Settings page logic in code-behind** (no VM), disabled toggles, hardcoded paths. Not MVVM-consistent.
6. **DashboardViewModel constructor reads config once** — does not react to profile changes made on Build Configuration page (no INotifyPropertyChanged subscription / no shared observable). Requires navigation back to dashboard or reload.
7. **Empty catch blocks** in ConfigurationService.Load/Save were improved (now logs via Debug.WriteLine) but still swallow; no structured logging, no user-facing failure surfacing. `App.OnLaunched` swallows config load failure silently.
8. **Language change requires restart** (WinUI resource limitation) — acceptable but UX friction; no in-app restart prompt beyond hint.
9. **Sidebar brand glyph is placeholder** ("NØ" text in border) — proper asset pending.
10. **Manifest includes `systemAIModels` capability** unused; should be removed.
11. **Documentation stale**: PROJECT_STATUS claims DISM/ISO permanently excluded by safety rules; user clarified intended product will support genuine media + Windows deployment tech. KNOWN_ISSUES says "ISO generation disabled by safety policy" — needs rewording. ROADMAP lists "configuration serialization service" as future though implemented.
12. **Graphify report stale** relative to HEAD (noted in prior audit; regenerated this phase → 387 nodes/524 edges).
13. **No tests** (no test project).
14. **Trimmed Release** blocked by MSIX tooling (NETSDK1102) — environment/tooling, not app code.
15. **Disabled toggles in UI** present fake enabled state; misleading. Need "Not configured"/explicit empty states.
16. **No host system info collection** (CPU/GPU/RAM/TPM/SecureBoot/activation) — required for Dashboard redesign.
17. **No OEM key reveal mechanism** with the required "never persist/log/export" guarantee.
18. **No build wizard state machine** or step validation/gating.

---

## D. Recommended Architecture for Redesign 1.0

### Layering
- **Presentation**: WinUI 3 views + ViewModels (MVVM). Introduce a Shell/Navigation host with typed routes.
- **Application Services**: Navigation, Project management, Configuration, System info, Localization, Logging.
- **Domain/Models**: Project, BuildConfiguration, Profile, Setting, BuildResult, BuildManifest.
- **Infrastructure**: Persistence (JSON files per project + app settings), Windows interop for system info (WMI/CIM via `Microsoft.Management.Infrastructure` or `System.Management`), optional future DISM interop isolated behind interfaces.

### Key Abstractions
- `IProjectService` — create/load/save/list/delete projects; track dirty state.
- `IConfigurationService` (exists) — extend to support profile recommended values + override tracking + restore-profile-defaults.
- `ISystemInfoService` — CPU/GPU/RAM/storage/TPM/SecureBoot/activation/OEM key (reveal-on-demand, no persistence).
- `IBuildReadinessService` — validates source+config+disk space; returns blocking errors/warnings.
- `ILogger` (structured) — replace Debug.WriteLine.
- `INavigationService` (exists) — extend with typed route + parameter + guard.

### Project Model
```
BuildProject {
  Id (Guid), Name, CreatedAt, ModifiedAt,
  Source: WindowsSourceInfo (path, edition index, language, arch, hash, verification status),
  Configuration: NovaConfiguration (+ overrides),
  Output: OutputOptions (path, filename),
  Status: ProjectStatus (NotConfigured/Configured/Ready/InProgress/Completed/Failed),
  History: List<BuildManifest>
}
```
Persisted as individual JSON files under `LocalFolder/Projects/{id}.json` + an index.

### Configuration Model (extend existing)
- Keep `NovaConfiguration` + `NovaProfile`.
- Add `Dictionary<string, ConfigurationSetting>` catalog with state (Default/Configured/Pending/Applied/Failed/RequiresRestart).
- Profile recommended values per setting; override tracking (`HasCustomOverrides`, per-key override flag).
- Restore profile defaults; reset all.
- Schema migration path (SchemaVersion bump + migration function).

### Navigation
- Replace string-tag switch with enum-based routes + `INavigationService.Navigate(Route, parameter)`.
- Shell: Dashboard + Settings always available; Build Wizard is a flow (Source → Config → Build → Completion) with step gating & back/next. Wizard can be launched from Dashboard "START CONFIGURATION" (new project) or "Resume project".

---

## E. Navigation Proposal

### Top-level
- **Dashboard** (landing): project overview, host system info, primary "START CONFIGURATION", resume existing project list.
- **Settings** (independent): App preferences, workspace/storage, language, history & diagnostics, updates, about.

### Build Wizard (guided flow)
- Step 01 Windows Source
- Step 02 System Configuration (profiles + granular settings)
- Step 03 Build ISO (output, validation, readiness)
- Step 04 Completion (result, checksum, history)

### Interaction
- Wizard shows progress indicator (step 1/4), back/next, cancel (with confirm if dirty).
- Dashboard remains reachable; wizard state persisted as a project.
- Settings accessible from any step via title bar / nav.

### Migration from current
Current NavigationView items map: Dashboard→Dashboard, Windows Source→Wizard Step 01, Build Configuration→Wizard Step 02, Build ISO→Wizard Step 03, Settings→Settings. Completion is new.

---

## F. Data Architecture

### Persistence locations
- App settings: `LocalSettings` (language) + `LocalFolder/app-settings.json` (paths, preferences).
- Projects: `LocalFolder/Projects/{guid}.json` + `LocalFolder/Projects/index.json`.
- Configuration: embedded in project; global default profile config in `LocalFolder/default-config.json` (or default profile templates in resources).
- Build history/manifests: `LocalFolder/History/{buildId}.json`.
- Logs: `LocalFolder/Logs/` (rolling).

### Serialization
- Source-generated `JsonSerializerContext` (already used) — extend for all models; versioned schema; migration on load.
- Atomic writes (already implemented) — keep; add write result (success/failure + error) to service API.
- Validation: enum values, required fields, range checks; reject unknown schema versions with migration attempt.

### Project lifecycle
- New project → defaults (Gaming profile, no source).
- Source change → revalidate configuration (mark dependent settings stale).
- Save on every meaningful change (debounced) + explicit Save.
- Resume → load project, restore wizard step.

---

## G. Implementation Roadmap (Redesign 1.0 phases)

1. **Phase B — Shell & Navigation rework**: typed routes, Dashboard/Settings shell, wizard container with step gating. Preserve existing pages by wrapping.
2. **Phase C — Project model & persistence**: IProjectService, project files, index, save/resume, dirty tracking.
3. **Phase D — Dashboard redesign**: host system info service, project overview, START CONFIGURATION, resume list. Remove remaining fabricated values.
4. **Phase E — System Configuration enhancement**: profile recommended values, granular settings catalog (privacy/diagnostics, components, gaming, streaming/audio), state machine (Default/Configured/Pending/Applied/Failed/RequiresRestart), override tracking, restore defaults.
5. **Phase F — Build wizard steps**: Source inspection (placeholder OK), Config (done-ish), Build readiness validation, Completion.
6. **Phase G — Settings completion**: wire toggles to persisted settings, path pickers, diagnostics/history, about.
7. **Phase H — Hardening**: structured logging, error surfacing, unit tests (config, profiles, persistence, migration), localization audit, manifest cleanup, Graphify sync.
8. **Phase I — Verification**: Debug+Release builds, runtime UI verification, accessibility, reduced-motion.

Each phase small and independently shippable; no ISO engine.

---

## H. Risks & Dependencies

- **WinUI 3 navigation complexity**: wizard step gating + back stack; recommend a single Shell page with a content Frame and a step progress control, not nested NavigationViews.
- **System info APIs**: TPM/SecureBoot/activation require P/Invoke or WMI; OEM key reveal must never persist/log/export — enforce in service + tests.
- **Configuration migration**: changing schema now (added SettingOverrides) requires migration test; current Load rejects unknown schema versions outright (data loss risk) — implement migration before further schema changes.
- **No test infrastructure**: setting up test project (MSTest/xUnit + WinUI test host) has friction; start with pure-logic unit tests for models/services.
- **Trimmed Release tooling**: resolve before shipping; don't disable MSIX packaging.
- **Localization completeness**: audit all 3 resw + x:Uid; missing keys cause fallback to English silently.
- **Future DISM/ISO integration**: keep behind interfaces; don't couple UI to servicing APIs.

---

## I. Preservation Plan (must keep during redesign)

- Cosmic purple/graphite theme tokens & NovaCardStyle.
- Exo 2 typography.
- 3-language localization infrastructure + OS detection + manual selector.
- Profile definitions (Gaming/Gaming & Streaming/Everyday) and persistence.
- Configuration service atomic save + fallback.
- Tagline "Your setup. Your experience."
- Genuine-media-only principle; never weaken security components.
- No fake data / no fabricated stats.

---

## Audit Verdict

The codebase is a solid Milestone-1 foundation with a working profile+config persistence layer. Redesign 1.0 is primarily: (1) restructure navigation into Dashboard/Settings + 4-step wizard, (2) introduce project management + persistence, (3) add system-info dashboard, (4) extend configuration with granular settings + state machine + overrides, (5) harden logging/tests. None of these require touching the ISO engine, which remains out of scope.

No source changes were made in this audit phase.
