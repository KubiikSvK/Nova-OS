# Data Model and Persistence

## 1. State ownership

Builder currently has two distinct persisted state areas:

1. **Project state** — per-build-project configuration and progress, managed by `IProjectService` / `ProjectService`.
2. **Application configuration** — application-level profile/preferences, managed by `IConfigurationService` / `ConfigurationService`.

The Wizard uses the current `BuildProject` as its main source of build state. Step ViewModels expose UI state and copy durable selections into the project model.

## 2. BuildProject

The Builder project model currently contains:

| Property | Meaning |
|---|---|
| `Id` | Project GUID |
| `Name` | User-facing project name |
| `CreatedAt`, `ModifiedAt` | UTC timestamps |
| `Source` | Shared `WindowsSourceSelection` model |
| `Configuration` | Selected profile and overrides |
| `Output` | Output directory and filename |
| `Branding` | Wallpaper/lock-screen/boot-logo paths and accent/name flags |
| `CurrentStep` | Persisted Wizard step |
| `Status` | Project/build lifecycle status |
| `History` | List of build manifests |

The current status enum in `BuildProject.cs` is `NotConfigured`, `Configured`, `ReadyToBuild`, `BuildInProgress`, `BuildCompleted` and `BuildFailed`.

A `BuildManifest` records a build GUID, timestamp, output path, file size, SHA-256, success flag and configuration summary.

## 3. Project persistence

`ProjectService` stores projects in:

`ApplicationData.Current.LocalFolder/Projects/`

The current implementation uses:
- one JSON file per project: `{ProjectId}.json`;
- an `index.json` containing project IDs;
- a temporary `.tmp` file for writes;
- `File.Replace` with a `.bak` backup when replacing an existing project file.

Serialization uses source-generated JSON metadata (`BuildProjectJsonContext`).

### Current save behavior

`SaveCurrentAsync()` returns `Task<bool>`. It updates `ModifiedAt`, writes the project file and updates the index. It returns false on caught exceptions and writes diagnostics to Debug output.

The Wizard's latest navigation logic checks the save result and reverts the in-memory current-step value if persistence fails. This was introduced in the audited baseline commit.

### Current limitations

- `CreateProject` starts `SaveCurrentAsync` fire-and-forget.
- Index persistence catches and logs failures internally; the project save can still return true even if index persistence failed.
- No explicit synchronization protects concurrent saves to the same project.
- No schema migration strategy beyond the configuration schema version is documented for project JSON.
- The service starts with a new in-memory project; startup project discovery/resume policy needs explicit validation.
- There is no workspace metadata or durable build-operation journal in the project model.
- Save failures are reduced to a boolean; user-facing diagnostic detail is not propagated through a structured result.

## 4. Application configuration

`NovaConfiguration` currently contains:
- `SchemaVersion`;
- `SelectedProfile`;
- `IsApplied`;
- `LastModified`;
- `SettingOverrides`;
- `HasCustomOverrides`.

The Builder architecture documentation records JSON persistence to:

`ApplicationData.Current.LocalFolder/nova-config.json`

The configuration service loads at application startup. Missing or invalid data falls back to defaults; reset restores and persists defaults.

The project model also contains its own `Configuration` property. The intended relationship between app-level selected profile and project-scoped configuration should remain explicit. A project build must be reproducible from its own persisted configuration and must not silently depend on whichever profile is currently selected globally.

## 5. Source metadata

The shared contracts file `NovaOS.Shared.Contracts/WindowsSourceModels.cs` contains Windows source selection and image-index data used by Builder. The Wizard persists values such as:
- ISO/WIM/ESD path and source type;
- SHA-256;
- architecture and Windows build;
- inspection status;
- image index list;
- selected image index and edition;
- language.

The inspected Wizard considers a source valid only when the path exists, checksum metadata is present, and image index metadata is available.

## 6. State transition and consistency concerns

The Wizard ViewModel serializes navigation attempts with a `SemaphoreSlim`. On forward navigation it validates the current step, runs exit/entry hooks, updates current step state and persists. If save fails, it reverts the current step/index in memory.

Further consistency work is required:
- If `OnExitAsync` or target `OnEnterAsync` mutates durable state before the save, rollback is not comprehensive.
- A target step can be entered before the new current step is persisted.
- Some source-step property-change handlers invoke saves fire-and-forget.
- Build status updates and history writes should be atomic at the project-operation level.
- A failed build should persist a useful failure record and recovery state without leaving contradictory status.

## 7. Recommended persistence evolution

1. Define a versioned project schema and migration policy.
2. Add structured persistence results with diagnostic details.
3. Serialize writes per project and make project/index consistency explicit.
4. Replace fire-and-forget persistence for important state transitions with awaited operations.
5. Add a project-owned workspace manifest and operation journal.
6. Record tool versions, source identity, edition metadata and build settings in the manifest.
7. Define retention and safe cleanup policies for workspace and backups.
8. Add crash/restart recovery tests for incomplete downloads, mounted images and interrupted builds.

## 8. Proposed workspace metadata

The accepted workspace design uses a stable project identity and a manifest such as `workspace.json`. The manifest should record:
- schema version and project ID;
- canonical workspace root;
- source origin (local or Fido), path and hash;
- media-copy and working-WIM paths;
- mount path and mount ownership;
- current operation and stage;
- timestamps and last known process/tool information;
- cleanup/recovery status.

This is a target design only; no `ProjectWorkspaceService` or workspace manifest was found in the audited Builder source.
