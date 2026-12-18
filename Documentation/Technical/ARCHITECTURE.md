# Solution Architecture

## 1. Overview

NØVA OS is a Windows-focused product composed of three WinUI applications and a shared contracts project:

- **NovaOS.Builder** — selects and inspects Windows installation media, applies the universal NØVA offline baseline and produces a customized installation ISO. It does not offer usage-profile selection.
- **NovaOS.Welcome** — first-run / welcome experience and post-install setup surface.
- **NovaOS.ControlCenter** — installed-system control and monitoring surface.
- **NovaOS.Shared.Contracts** — shared model contracts, currently including Windows source and image-index data.

The repository also contains **NovaOS.Builder.Tests**, a test executable that links selected production source files into the test project.

The solution is Windows-specific. Builder targets `.NET 10` with `net10.0-windows10.0.26100.0`, WinUI 3 and Windows App SDK 2.7.2. The minimum target platform declared by Builder is Windows 10 build 17763; actual functionality can require newer Windows capabilities and must be validated on the declared supported OS matrix.

## 2. Repository and project boundaries

| Project | Primary responsibility | Main technology |
|---|---|---|
| `NovaOS.Builder` | Offline Windows image preparation and ISO build | .NET 10, WinUI 3, MVVM, Windows App SDK |
| `NovaOS.Welcome` | Welcome and first-run experience | WinUI 3, MVVM |
| `NovaOS.ControlCenter` | Installed OS control and monitoring | WinUI 3, MVVM |
| `NovaOS.Shared.Contracts` | Shared source/image DTOs | .NET class library |
| `NovaOS.Builder.Tests` | Unit and component tests for selected Builder services/core | MSTest, Moq |

The three UI applications currently contain mirrored copies of several models and services (for example project/configuration contracts and project service abstractions). Do not assume that a type with the same name in different projects is the same CLR type or that all copies are automatically synchronized. The dedicated shared contracts project is a narrower boundary; its current use is explicit in the Builder project reference.

## 3. Builder runtime composition

### Application startup

Builder startup is handled by `NovaOS.Builder/App.xaml.cs`:

1. Initialize WinUI resources.
2. Restore the saved application language from `ApplicationData.Current.LocalSettings`; if absent, detect the OS language and map Czech to `cs-CZ`, Slovak to `sk-SK`, otherwise use `en-US`.
3. Load persisted configuration through `IConfigurationService`.
4. Create and activate `MainWindow`.
5. Capture the UI `DispatcherQueue` for UI-thread dispatch.
6. Append unhandled application exceptions to `nova-app-crash.log` in the app LocalFolder; the current handler marks the exception handled after logging.

A failure to load configuration is intentionally non-fatal to startup.

### Dependency injection

Builder composes services in `ViewModelLocator` using `Microsoft.Extensions.DependencyInjection`.

Singleton registrations include project/configuration/navigation services, image inspector, localization, Fido process/integrity components and ISO download service. ViewModels and Wizard step instances are registered transiently. The Wizard ViewModel resolves four step instances from the service provider and retains those instances for its lifetime.

The current locator creates a static service provider. No explicit disposal lifecycle for that provider is visible in the audited code.

### UI and MVVM

- WinUI 3 XAML views render the UI.
- CommunityToolkit.Mvvm source generators provide observable properties and relay commands.
- ViewModels coordinate UI state and services.
- Services own external I/O, persistence, image inspection and download process boundaries.
- Models represent project/configuration state.
- Localization uses `.resw` resource files and `ILocalizationService`.

## 4. Navigation model

Builder defines typed top-level routes in `Services/NavigationRoute.cs`:

- `Dashboard`
- `BuildWizard`
- `Settings`

`NavigationService` maps routes to page types and supports registered/ad-hoc navigation guards. The Wizard itself has four logical states:

1. `WindowsSource`
2. `BuildIso`
3. `Completion`

The Wizard state machine lives in `WizardViewModel`; step behavior is represented by `IWizardStep` implementations. `BuildWizardPage.xaml` contains a nested `Frame` named `WizardFrame`, but the audited page code-behind does not navigate that frame to step pages. The page exposes the Wizard ViewModel and handles Back/Next/Cancel. The actual content composition between this nested frame and the separate step pages needs an explicit runtime/UI audit before treating the nested-page architecture as complete.

The Cancel handler currently navigates directly to Dashboard rather than using the typed navigation service or a guard. It does not show a confirmation prompt in the audited code.

## 5. High-level component map

```mermaid
flowchart TD
    User[User] --> Shell[Builder MainPage / Navigation]
    Shell --> Dashboard[Dashboard]
    Shell --> WizardPage[BuildWizardPage]
    Shell --> Settings[Settings]
    WizardPage --> WVM[WizardViewModel]
    WVM --> Source[WindowsSourceWizardStep]
    WVM --> Baseline[Universal offline baseline]
    WVM --> Build[BuildIsoWizardStep]
    WVM --> Complete[CompletionWizardStep]
    Source --> Inspector[IWindowsImageInspector]
    Source --> Fido[IFidoProvider]
    Fido --> PowerShell[PowerShell + bundled Fido]
    Source --> Downloader[IWindowsIsoDownloadService]
    Build --> DISM[DISM / PowerShell]
    Build --> Media[robocopy / oscdimg]
    WVM --> Projects[IProjectService]
    Projects --> ProjectJson[Per-project JSON + index]
    Baseline --> DISM
```

This diagram represents the target profile-neutral Wizard architecture, not the current runtime dependency graph. The audited code still contains the legacy SystemConfiguration/profile-selection step until a separately authorized implementation change removes it.

## 6. Cross-application integration

The intended product journey is Builder creates one universal Windows installation image without Gaming/Streaming/Everyday selection. Welcome detects hardware and performs initial post-install configuration, including applying a suitable initial usage profile when supported. Control Center provides ongoing profile switching, settings and rollback. Builder contains code to inject `Autounattend.xml`, `SetupComplete.cmd` and optionally copy adjacent Welcome/Control Center MSIX packages into the offline image.

Important limitation: the current build code copies MSIX files only if they exist beside the Builder executable. The presence of those files does not by itself prove package registration, dependency installation, signing compatibility or successful first-boot provisioning. Those behaviors need a dedicated integration test on a clean Windows installation.

## 7. Architectural principles

- Keep UI responsive; long-running work belongs in asynchronous services.
- Keep project state in a single explicit project model and persist transitions deliberately.
- Keep Windows source media immutable.
- Use isolated, project-owned working directories for destructive servicing operations.
- Treat external process invocation as a managed lifecycle: arguments, output, exit code, timeout, cancellation and cleanup.
- Preserve critical Windows security and servicing components.
- Keep contracts explicit between applications; avoid accidental divergence between mirrored types.
- Document the difference between design intent and verified runtime behavior.

## 8. Architecture items requiring follow-up

See [Known Gaps and Roadmap](KNOWN_GAPS_AND_ROADMAP.md), especially Wizard view composition, workspace ownership/recovery, cross-app contracts, build process lifecycle and runtime integration.


## 9. Universal ISO baseline and runtime profiles

- Builder always produces the same universal NØVA offline baseline for a given Windows source and approved tweak catalog. The Wizard must not ask the user to select Gaming, Streaming, Everyday or another usage profile.
- ISO-based changes are limited to approved, hardware-independent baseline changes that should be present before first sign-in (for example approved component/provisioning removal, consumer-experience defaults, privacy defaults and validated service/task defaults).
- Usage and hardware-specific performance tuning is not applied during offline ISO servicing. Welcome owns first-run hardware detection and initial post-install configuration; Control Center owns ongoing runtime profiles (Gaming, Streaming, Everyday) and user overrides.
- Profile definitions/manifests may be shipped as data for Welcome/Control Center, but Builder must not branch the ISO build or inject profile-specific offline tweaks.
- This is the target architecture. Existing profile-selection UI/configuration code is legacy implementation that must be audited and retired in a separate implementation change; this documentation update does not modify application code.
