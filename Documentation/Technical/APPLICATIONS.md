# Application Responsibilities and Implementation State

## 1. NovaOS.Builder

### Responsibility

Builder is the authoring tool. It selects a Windows source, inspects the image, stores source metadata, configures a NØVA profile and runs an offline image/ISO build.

### Main implementation areas

| Area | Key code | Current state |
|---|---|---|
| Startup and language | `App.xaml.cs` | Implemented; language preference restored/detected |
| Dependency injection | `ViewModelLocator.cs` | Implemented; static service provider |
| Navigation | `Services/NavigationRoute.cs`, `INavigationService.cs` | Typed top-level routes and guard support implemented |
| Project persistence | `Services/ProjectService.cs` | JSON per project and index implemented |
| App configuration | `ConfigurationService.cs`, `NovaConfiguration.cs` | JSON persistence and profile state implemented |
| Source inspection | `WindowsImageInspector.cs` | Implemented in code; runtime behavior needs Windows verification |
| Fido URL resolution | `FidoProvider.cs` | Implemented with script integrity check and process abstraction |
| ISO download | `WindowsIsoDownloadService.cs` | Implemented with streaming, progress, cancellation and staging file |
| Wizard | `ViewModels/Wizard/*` | State machine and four step classes implemented; integration audit required |
| ISO build | `BuildIsoWizardStep.cs` | Existing build implementation; major product and reliability gaps remain |
| Tweak catalog | `TweakCatalog.cs` | Definitions/catalog exist; catalog presence does not prove all tweaks are applied |

### User-facing profile model

`NovaProfile` currently defines:

- `NotSelected`
- `Gaming`
- `GamingAndStreaming`
- `Everyday`

`NovaConfiguration` stores a schema version, selected profile, application state, last-modified timestamp and per-setting overrides. The current build step writes a profile marker and branding metadata into the offline image. Do not describe every item in the tweak catalog as an implemented DISM/registry/service operation: the catalog contains recommendation metadata and markers, and the complete application of all entries is not demonstrated by the inspected pipeline.

### UI design and localization

Builder uses a graphite/dark visual system with violet accent and Exo 2 font assets. Resource files exist for Czech, English and Slovak (`cs-CZ`, `en-US`, `sk-SK`). The project file declares `cs-CZ` as default language and `en-US` as neutral resources language.

## 2. NovaOS.Welcome

### Responsibility

Welcome is the first-run and post-install user experience. It is intended to consume setup/profile/branding information produced by Builder and guide the user through the initial experience.

### Current source footprint

The project contains WinUI startup/window/page structure, dashboard and welcome ViewModels, project/configuration/system information services, localization resources, shared visual styling and vision documentation.

### Verification status

This documentation pass did not perform a full method-by-method audit of Welcome's onboarding workflow or validate a clean installation using a generated image. Treat end-to-end post-install behavior as **needs verification** until the Welcome code, setup scripts, MSIX registration and first-boot behavior are tested together.

## 3. NovaOS.ControlCenter

### Responsibility

Control Center is the installed-system management and monitoring surface. Its source includes a ControlCenter ViewModel, dashboard/settings pages, system information and system monitoring services.

### Current source footprint

The project contains WinUI startup/window/page structure, models, project/configuration services, navigation, localization, visual styling and system monitoring.

### Verification status

This documentation pass did not perform a full audit of every Control Center action or validate all system changes on a live installation. Do not claim that all advertised settings are fully implemented or reversible without action-by-action verification.

## 4. NovaOS.Shared.Contracts

The shared contracts project currently contains Windows source model definitions in `WindowsSourceModels.cs`. Builder references this project explicitly.

This is not yet a complete shared domain model for all three applications. Similar project/configuration classes also exist in the application projects. Future cross-application work should decide which models are canonical and introduce versioned contracts deliberately rather than copying types opportunistically.

## 5. Builder tests

`NovaOS.Builder.Tests` targets `.NET 11` and links selected Builder service/core source files directly. This enables tests for Fido, ISO download and build-core abstractions without referencing the full WinUI application project. It also means the test project does not automatically test the complete application composition, XAML bindings, navigation or all Wizard step implementations.

The latest repository security audit records 35 passing tests. That result is historical evidence from the audit, not a fresh test execution performed while writing this document.
