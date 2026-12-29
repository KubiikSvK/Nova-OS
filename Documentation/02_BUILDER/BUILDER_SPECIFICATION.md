# NØVA OS Builder --- Product & Technical Specification

## 1. Mission

Builder is an offline Windows image preparation and installation-media
creation tool. It is not primarily a post-installation optimizer. It
starts from genuine Microsoft Windows installation media or a
user-supplied source.

## 2. Primary workflow

**Windows source → inspection → configuration → supported offline
customization → build → validation → ISO and/or bootable USB.**

The user-facing Wizard has four logical stages. Internal implementation
may contain more substeps.

### Stage 1 --- Windows Source

-   Select an existing ISO or supported mounted installation source.
-   Or discover/download Windows through official Microsoft
    infrastructure.
-   Inspect release/build, editions, architecture, language, image
    indexes, WIM/ESD metadata, file size and SHA-256 where available.
-   Distinguish a calculated hash from a hash matched against a trusted
    reference.
-   Report source suitability and errors in understandable language.

Fido is a reference for the Microsoft download discovery/selection
experience. Its GPL-3.0 license must be reviewed before copying,
adapting or distributing code. Do not invent endpoints or use unofficial
ISO hosts.

### Stage 2 --- Configuration

-   Select edition and supported installation options.
-   Select a profile and review each proposed change.
-   Show compatibility implications and whether a setting is applied
    offline or handed to a post-install component.
-   Persist the project so it can be resumed.

### Stage 3 --- Customization

-   Apply only supported offline servicing/customization operations.
-   Separate image servicing, configuration, branding, package handling
    and validation into services.
-   Validate tool availability and versions (for example DISM and
    Windows ADK/OSCDIMG where appropriate).
-   Do not assume every Windows component can be removed offline.
-   Do not patch protected Windows binaries for cosmetic branding.

### Stage 4 --- Build & Output

-   Produce ISO and/or bootable USB when supported.
-   Validate output readability, expected files, boot configuration and
    integrity.
-   Record source, selected settings, tools, output paths, hashes and
    validation results.
-   Clean up temporary files safely and only when ownership is
    established.

## 3. Dashboard

Dashboard is an informative overview, not a shortcut launchpad. It
should show: - Host system details, where reliably available. - Active
project and source. - Target computer, if known. - Selected profile and
configuration. - Validation/readiness state. - Actual progress and next
available step.

Do not add a "Quick Actions" card or reintroduce the same concept under
another label.

## 4. Host vs Target

Host is the machine running Builder. Target is the machine receiving
Windows. They must never be conflated. Hardware/firmware requirements of
the target must not be inferred from the host.

## 5. Architecture

Known technology baseline: - C# / .NET 10 - WinUI 3 and Windows App
SDK - MVVM and CommunityToolkit.Mvvm - Dependency injection - `.resw`
localization - JSON-based project persistence in the existing design

Exact package versions and current project references must be confirmed
from the repository before implementation.

Suggested responsibility boundaries: - Shell/navigation - Dashboard and
Wizard UI - ViewModels - Project/configuration domain models - Source
acquisition provider - ISO/source inspection - Windows image servicing -
Branding/customization - Media building - USB creation -
Readiness/compatibility validation - Build history/manifest -
Localization and persistence

Long-running downloads, DISM servicing, hardware polling and media
creation must not run inside UI code-behind. Use async operations,
cancellation, progress and structured errors.

## 6. Windows identity and safety

Intended branding may extend to installation media, WinPE/Setup/OOBE and
installed desktop where supported. Respect Windows edition restrictions
and documented mechanisms. Do not patch protected DLLs,
credential-provider components or other protected binaries for cosmetic
effects. Never claim an unsupported customization works on a given
edition.

## 7. Security and recovery

-   Validate source and destination paths.
-   Avoid overwriting user files without explicit confirmation.
-   Use isolated temporary workspaces.
-   Verify tool exit codes and outputs.
-   Support cancellation and safe cleanup.
-   Preserve build manifests and useful logs after failure.
-   Explain whether a partial image/output remains.

## 8. Acceptance criteria

-   A valid source can be selected and inspected.
-   Unsupported or malformed sources fail with a useful explanation.
-   Download provider uses official Microsoft infrastructure and reports
    truthful progress.
-   Hash calculation and trusted verification are distinct states.
-   Host and Target are distinct throughout the workflow.
-   Profiles expose individual changes and do not silently disable
    essential security.
-   Build output is independently validated.
-   Project can be saved and resumed.
-   No success state is displayed without evidence.
-   All UI and dynamic messages are localized.


## 9. UI-first application shell and incremental implementation

### 9.1 Implementation sequence

The preferred development sequence is to build the complete, runnable desktop application shell and its user-facing structure first, then connect real capabilities incrementally.

The first deliverable is not a static mockup, design image or CLI prototype. It is a launchable desktop application that establishes the intended Builder experience.

The shell should include:

- Main application window and NØVA Builder visual identity.
- Primary navigation and all planned top-level pages.
- Page layouts, content panels, dialogs and shared UI components.
- Consistent interaction patterns, notifications and status presentation.
- Honest placeholder states for capabilities that are not implemented.
- UI state handling for idle, ready, running, progress, cancellation, success, warning and failure.

The screen structure should reflect the complete Builder workflow described in this specification. A page may initially contain placeholders, but it must not simulate real operations or claim success.

### 9.2 Incremental capability integration

After the shell is runnable and navigable, implement and connect real functionality one page or workflow at a time.

For each increment:

1. Define the real use case and its inputs, outputs and failure conditions.
2. Implement domain/application behavior outside UI code-behind.
3. Expose a focused application-facing interface to the UI.
4. Connect the page to the real operation and its observable state.
5. Verify success, failure, cancellation and relevant edge cases.
6. Remove or replace the corresponding placeholder only when the real behavior is verified.

Do not implement every backend capability in isolation before building the application, and do not build a large UI full of inert controls without a path to real behavior.

### 9.3 Separation of responsibilities

- **UI / desktop shell:** layout, navigation, user input, accessibility, localization and presentation of application state.
- **Application layer:** use cases, workflow orchestration, progress, cancellation and error translation.
- **Domain/core:** product rules, validation and concepts that can be tested without launching the GUI.
- **Windows/platform adapters:** filesystem, process execution, DISM, PowerShell, Windows APIs and other operating-system integrations.

Long-running operations must remain outside UI code-behind. UI state must reflect actual operation state; no fake progress or simulated success is permitted.

Avoid speculative frameworks and premature shared abstractions. Introduce an abstraction when it provides a clear boundary or enables meaningful testing; extract shared code only when its responsibility is genuinely common.

### 9.4 First milestone

The first milestone is:

- A real, buildable and launchable Builder desktop application.
- Complete planned navigation and initial page layouts.
- Working navigation and representative interactions.
- Honest placeholder states for unfinished capabilities.
- At least one small, real end-to-end workflow proving the UI-to-application boundary.
- A reproducible build and a clean separation between source files and generated output.

This milestone establishes the product shell; it does not mean the full Windows installation-media pipeline is implemented. The full mission and acceptance criteria in this specification remain unchanged.
