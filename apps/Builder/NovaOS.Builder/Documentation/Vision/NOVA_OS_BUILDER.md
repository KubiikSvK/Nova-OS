# NØVA OS Builder — Product & Technical Specification

**Component:** NØVA OS Builder  
**Role:** Windows source acquisition, offline customization, installation-media generation and deployment preparation  
**Target output:** NØVA-customized Windows 11 installation ISO and bootable USB  
**Current known application baseline:** C# / .NET 10 / WinUI 3 / Windows App SDK / XAML / MVVM  
**Primary target edition for first release:** Windows 11 Pro x64  
**Document status:** Product and architecture reference; implementation status must be verified in repository.

---

# 1. Mission and product definition

NØVA OS Builder is a Windows Media Creation Tool-like application with a full customization and deployment pipeline. The user should be able to download a genuine Windows ISO from Microsoft's official infrastructure or select a local ISO, inspect it, choose a NØVA configuration profile, adjust individual tweaks, apply supported modifications directly to the offline Windows image, integrate NØVA branding and NØVA applications, build a validated ISO and create bootable USB media.

The Builder is the **factory for the NØVA installation**. It prepares the image that will later be installed on a target PC.

It is not:
- a new operating system kernel;
- an unofficial Windows distribution sourced from third parties;
- primarily a post-installation optimizer;
- a wrapper that requires Rufus or another external GUI to complete the normal workflow;
- a place to implement all ongoing management features.

## 1.1 Responsibility boundary

**Builder / offline image:**
- source discovery and download;
- ISO/WIM/ESD inspection;
- edition, architecture and language selection;
- profile resolution;
- supported offline debloat and configuration;
- offline driver injection where suitable;
- provisioning Welcome and Control Center packages;
- setup answer file and supported installation branding;
- ISO creation, validation and USB creation.

**Welcome / first user session:**
- first-run guidance after Windows Setup and OOBE;
- detect actual target hardware and installation state;
- finish runtime-only settings;
- install drivers whose vendor installer requires a running OS;
- install selected applications and components;
- explain remaining tasks and obtain consent;
- transfer the user to Control Center.

**Control Center / ongoing system:**
- application lifecycle;
- driver/update management;
- supported profile controls;
- system health and integrity;
- ongoing maintenance and safe optimization.

The Builder must pass a versioned configuration/build manifest to the installed system so Welcome and Control Center know what was selected and what was already applied. They must not blindly reapply offline changes.

# 2. User journey and four-stage Wizard

The user-facing Wizard has four stages. Internal jobs may contain many operations, but the main flow remains coherent and continuous.

## Stage 1 — Windows Source

### 1A. Use local ISO
- Browse for ISO.
- Verify file exists and can be read.
- Calculate SHA-256.
- Mount/inspect ISO.
- Discover `install.wim` or `install.esd`, image indexes, edition names, build, architecture and language.
- Check boot files and required setup structure.
- Preserve the original file; never modify it in place.
- Clearly distinguish a calculated hash from a hash matched against a trusted Microsoft reference.

### 1B. Download Windows
Provide a built-in download experience similar to Media Creation Tool and inspired by Fido:
- discover currently available Windows retail releases from official Microsoft endpoints;
- choose release, language and architecture where the official flow supports them;
- retrieve a fresh download URL dynamically;
- stream to a user-selected path;
- show progress, bytes, speed and ETA only when calculable;
- support pause/resume only if the underlying server/range behavior supports it;
- cancel safely and clean partial files only with clear state;
- retry transient network failures with bounded backoff;
- validate file size and ISO structure after download.

**Fido reference:** `pbatard/Fido` is a PowerShell script designed to automate access to official Microsoft retail ISO links. Its upstream repository declares GNU GPL v3.0 or later. Treat it as a behavioral/technical reference. Do not copy, translate, embed or distribute Fido code without a deliberate GPL compliance decision. Prefer an isolated provider interface and an independently implemented Microsoft-source discovery flow, subject to current Microsoft endpoint behavior and legal review. Do not hardcode expiring download URLs. Do not use unofficial hosts, torrents or UUP dump.

**Architecture recommendation:** `IWindowsSourceProvider` with provider implementation isolated from UI. The provider returns a typed release/catalog model and a time-limited download descriptor; the download service handles transfer. Endpoint changes must not require rewriting the Wizard.

### Source inspection model
Capture:
- source path and source type;
- source hash and hash trust status;
- Windows release/build;
- image file type;
- image indexes and names;
- edition identifiers;
- architecture;
- languages;
- required disk/workspace estimate;
- inspection warnings and errors.

Do not let the user pick Home/Pro before inspecting the actual source contents.

## Stage 2 — NØVA Configuration

### Profiles
Initial profiles:
- Gaming
- Gaming & Streaming
- Everyday
- Custom

A profile is a baseline of recommended choices, not a locked preset. Users can change every supported option and save their own profiles.

### Tweak catalog categories
- Debloat & System Cleanup
- Privacy & Diagnostics
- Windows Services
- Windows Features
- Gaming Optimization
- Installation Compatibility
- Windows Security
- Windows Defaults & Experience
- NØVA Branding
- Driver and application preparation (only where relevant to offline/first-run handoff)

Each tweak definition should include:
- stable ID and schema version;
- display name/description resource keys;
- category;
- default and profile values;
- allowed values and validation;
- application phase: `OfflineImage`, `SetupPass`, `FirstRun`, `Runtime`, `ControlCenterManaged`;
- supported Windows editions/builds;
- dependencies/conflicts;
- risk level and reversibility;
- required privileges/tooling;
- detection/verification method;
- rollback or remediation strategy;
- whether restart is required.

Do not make the catalog a collection of arbitrary registry snippets. Every setting needs an evidence-based implementation and validation path.

### Profile resolution
Resolve profile defaults plus user overrides into a deterministic configuration manifest. The same manifest and source should produce the same intended configuration. Record the effective value and provenance (profile default, user override, compatibility override).

### Security defaults
Defender, Firewall, Windows Update, Secure Boot/TPM checks, servicing stack, recovery and essential security functions remain protected. Never promise zero telemetry. Reduce optional diagnostics only where supported and accurately describe required service communication.

## Stage 3 — Build & Deployment

### 3A. Offline Windows image pipeline

Recommended logical sequence:
1. Validate source and project.
2. Prepare isolated temporary workspace.
3. Extract/copy source media.
4. Identify selected image index.
5. Mount image with DISM.
6. Apply offline-supported package/app/feature/registry/driver operations.
7. Stage NØVA Welcome and Control Center package payloads.
8. Provision supported app packages into the offline image.
9. Add supported answer-file configuration and setup payload.
10. Apply installation branding using documented/supported mechanisms.
11. Commit and unmount image.
12. Rebuild ISO using supported boot metadata and tooling.
13. Validate resulting ISO and image.
14. Generate manifest and hashes.
15. Keep output; clean temporary workspace only after verified success.

Use DISM and Windows ADK deployment tools rather than reimplementing Windows image servicing. Windows ADK includes deployment tools; WinPE is a separate add-on. Use a compatible ADK/WinPE version for the target Windows release. OSCDIMG is a candidate for ISO authoring where included and appropriate. Validate its availability and licensing/distribution implications. Do not assume it is installed on every user PC.

### 3B. What can be customized offline
Subject to Windows version, edition and image type:
- provision/remove selected provisioned inbox AppX packages;
- add/remove supported packages/features;
- add selected signed third-party INF drivers;
- apply offline-servicing answer-file settings;
- apply documented offline registry defaults;
- add NØVA application packages for new user accounts;
- add setup scripts/payload for supported setup passes;
- set supported OEM/installation metadata and branding assets;
- configure default wallpaper/theme resources where supported.

Important caveats:
- DISM driver injection supports INF packages; it does not convert arbitrary vendor EXE installers into offline drivers.
- Adding drivers recursively can bloat an image and create conflicts. Curate by hardware class and target.
- Do not remove inbox drivers casually; a required storage/network/boot driver can make installation unusable.
- AppX provisioning requires package dependencies and licensing/region requirements to be handled correctly.
- Not every registry key or setting is supported offline.
- Do not patch protected Windows binaries for cosmetic branding.

### 3C. NØVA app integration into the image
Welcome and Control Center must be included in the resulting installation image, not downloaded as an afterthought by default.

Recommended candidate approach:
- build each app as a signed MSIX package (or another deliberately selected Windows package format);
- provision the package into the offline image using supported DISM AppX provisioning where package type, dependencies, license and target Windows version allow it;
- include all required framework/dependency packages and architecture variants;
- verify package registration/provisioning in a clean VM and on physical hardware;
- place a small, signed first-run bootstrapper/configuration payload in a supported setup location if required.

This is **to validate**: WinUI 3 packaging, Windows App SDK runtime dependencies, MSIX framework dependencies, offline provisioning and first-run launch must be prototyped together. If MSIX provisioning is unsuitable for a specific app or target, choose a signed MSIX/App Installer or MSI/EXE deployment path with explicit installation timing and servicing behavior. Do not assume a package is installed for all users merely because its files exist in the ISO.

### 3D. Setup and branding
Use supported Windows Setup answer-file passes:
- `windowsPE` for setup environment configuration;
- `offlineServicing` for supported offline servicing;
- `specialize` for machine-specific configuration;
- `oobeSystem` for supported OOBE settings;
- first-logon mechanism for user-session tasks.

Do not confuse `oobeSystem` with a normal desktop launch. Windows OOBE occurs before the normal shell and first user session. Welcome should launch after OOBE/first user logon using a tested, supported mechanism such as a carefully designed FirstLogonCommands/bootstrapper or scheduled-task registration. Avoid replacing the Windows shell or hijacking protected system components. Test the exact ordering, elevation, UAC, user account type and restart behavior.

### 3E. ISO creation
- output folder and filename chosen by user;
- optional direct-to-USB workflow if supported without retaining permanent ISO;
- bootable ISO metadata preserved;
- output size and hash reported;
- validate ISO can mount and contains expected files;
- validate WIM/ESD indexes and app provisioning;
- perform VM boot/install smoke test before release;
- never overwrite source or prior build silently.

### 3F. USB Creator
- enumerate removable devices with stable device identity, model, capacity and bus type;
- distinguish removable USB from fixed disks and system volumes;
- show target identity and destructive consequences;
- require explicit confirmation immediately before writing;
- use supported partitioning/filesystem/boot layout for UEFI; Legacy BIOS only if intentionally supported;
- handle FAT32 file-size limitations and supported split-WIM strategy where necessary;
- verify written content and boot structure;
- offer safe eject.
Never use drive letter alone as device identity. Never auto-format or select the system disk.

### 3G. Install on This PC
**Upgrade:** invoke supported Windows Setup upgrade flow only when edition/language/architecture/path supports it. Do not promise retention unless Setup confirms it.

**Clean install:** prepare bootable media and restart instructions. Do not attempt to wipe the running system from inside the normal desktop. No automatic partition deletion or formatting. User must explicitly choose and confirm the target disk/partition in the supported installation workflow.

## Stage 4 — Completion
Completion is a final result page in the same shell:
- operation result;
- source and edition;
- profile and configuration summary;
- actual offline operations;
- Welcome/Control Center package versions and provisioning status;
- ISO path/hash/validation or USB device/write verification;
- next safe action.
No Edit Configuration button. No nested shell/window. Start Installation only if valid media is ready. Never claim an OS installation completed when only media creation succeeded.

# 3. Application architecture

Keep UI, domain and platform operations separate.

Recommended solution areas (names are suggestions; align with existing repo):
- `NovaOS.Builder.App` — WinUI shell, navigation, composition root.
- `NovaOS.Builder.Domain` — entities, value objects, configuration/tweak contracts.
- `NovaOS.Builder.Application` — use cases/orchestration.
- `NovaOS.Builder.Infrastructure.Windows` — DISM, WIM, registry, device enumeration, OS APIs.
- `NovaOS.Builder.Infrastructure.Download` — Microsoft source provider and download.
- `NovaOS.Builder.Infrastructure.Storage` — projects, manifests, build history.
- `NovaOS.Builder.Infrastructure.Packaging` — app provisioning and ISO authoring.
- `NovaOS.Shared.Contracts` — versioned contracts shared with Welcome/Control Center.
- `NovaOS.Shared.Localization` — resource conventions if shared assembly is practical.

Do not split into many projects prematurely. First preserve clear boundaries in folders/interfaces; split assemblies when the codebase and deployment requirements justify it.

### Core services/interfaces
- `IWindowsSourceProvider`
- `IWindowsDownloadService`
- `IWindowsImageInspector`
- `IWindowsImageServicingService`
- `IConfigurationProfileService`
- `ITweakCatalogService`
- `IConfigurationResolver`
- `IAppProvisioningService`
- `IWindowsSetupCustomizationService`
- `IIsoBuilder`
- `IUsbDeploymentService`
- `IReadinessService`
- `IProjectService`
- `IBuildManifestService`
- `IBuildHistoryService`
- `IToolchainDiscoveryService`
- `IProgressReporter` / operation result contracts.

Long operations must be asynchronous, cancellable, observable and resumable only when safe. Run external tools with argument lists rather than shell-concatenated strings; validate paths; capture stdout/stderr; record exit codes; enforce timeouts; avoid deadlocks; never log secrets. Do not let UI code construct arbitrary DISM commands.

# 4. Data model and manifests

Recommended entities:
- `BuildProject`
- `WindowsSource`
- `WindowsImageIndex`
- `ConfigurationProfile`
- `TweakDefinition`
- `TweakSelection`
- `ResolvedConfiguration`
- `BuildOperation`
- `BuildManifest`
- `ToolchainManifest`
- `DeploymentTarget`
- `BuildHistoryEntry`
- `AppPayload`
- `BrandingManifest`
- `ValidationReport`

Manifest should contain:
- schema version;
- project ID and timestamps;
- source identity, hash and trust status;
- Windows build/index/edition/architecture/language;
- profile ID/version;
- effective tweak selections and phases;
- offline operations actually executed;
- post-install tasks to be handled by Welcome/Control Center;
- app package IDs/versions/hashes;
- tool versions;
- output path/hash/validation;
- warnings and operation logs references.

No passwords, product keys or secrets in JSON manifests. Protect local project storage and use schema migration.

# 5. Technology and library recommendations

## Existing/known baseline
- C# and .NET 10.
- WinUI 3 and Windows App SDK.
- XAML.
- MVVM.
- CommunityToolkit.Mvvm.
- Dependency injection.
- `.resw` resources for `cs-CZ`, `sk-SK`, `en-US`.
- JSON persistence.

Confirm exact versions from `.csproj` and lock/package files before documenting as installed.

## Recommended candidates (not all approved dependencies)
- `Microsoft.Extensions.DependencyInjection` — service composition.
- `Microsoft.Extensions.Hosting` — generic host/lifetime if useful in desktop app.
- `Microsoft.Extensions.Http` / `IHttpClientFactory` — resilient HTTP client management.
- `System.Text.Json` — versioned manifests and profile serialization.
- `Microsoft.Data.Sqlite` — build history/job state if relational queries become useful.
- Serilog — structured rolling logs, privacy filters and correlation IDs.
- CommunityToolkit.Mvvm — existing MVVM observable state and commands.
- Windows SDK APIs / Win32 / PowerShell DISM module — Windows-specific functionality.
- Windows ADK Deployment Tools — DISM, Windows SIM and image tooling; WinPE add-on for WinPE creation.
- OSCDIMG — candidate ISO authoring utility; verify presence and redistribution/licensing before bundling.
- Windows System Image Manager (Windows SIM) — author/validate answer files during development.
- Graphify — project knowledge graph according to installed skill.

Do not add a third-party ISO parser, archive library, driver database or process wrapper until a specific gap is demonstrated. Evaluate maintenance, license, architecture, supply-chain and offline deployment impact first.

# 6. Localization, UI and design

- `cs-CZ` is default, `sk-SK` and `en-US` supported.
- All XAML and dynamic ViewModel strings localized through `.resw`/resource service.
- No hardcoded UI strings or raw resource keys.
- Localize validation, logs shown to users, progress, dialogs, warnings, tweak descriptions and profile names.
- Cosmic Graphite visual system; Exo 2; dark graphite surfaces, restrained purple/violet and silver.
- Premium technical feel, not noisy RGB gamer styling.
- Single persistent application shell and Wizard host. Never stack Wizard windows or duplicate shell/header/progress controls.

# 7. Dashboard requirements

Dashboard is informational and must not contain a Quick Actions card/section.

- Host System: real Windows, CPU, GPU, RAM, storage, board/BIOS, UEFI, TPM, Secure Boot, Defender/Firewall where available.
- Host and Target clearly separate.
- Before You Install checklist: backups, network drivers, hardware compatibility, USB, license, power, account access.
- Project Overview: active project/source/edition/profile/configuration/validation.
- System Readiness: Host, Target, storage, source, configuration, tools.
- Build/deployment history and resumable projects.
- Unknown values shown as localized Unavailable; never fabricate or hardcode measurements.

# 8. Security, reliability and testing

- Preserve Defender, Firewall, Windows Update, recovery and servicing.
- Prefer signed drivers and signed app packages.
- Verify downloaded source and app payload hashes; record trust level.
- Use least privilege; elevate only for operations that require it.
- Treat external tool invocations as privileged boundaries.
- No arbitrary command execution from tweak catalog.
- Keep audit logs for destructive operations.
- USB and disk operations require explicit confirmation and device identity verification.
- Test source inspection against WIM and ESD, multiple indexes and language/architecture combinations.
- Test clean ISO build, output validation, USB creation and boot.
- Test VM installation on supported firmware modes and target configurations.
- Test app provisioning and Welcome launch on fresh local user accounts.
- Test failure recovery: low disk space, cancellation, corrupt source, network interruption, missing ADK, DISM failure, USB removal.
- Test Windows Update servicing after customization.
- Use unit tests for profile resolution and tweak validation; integration tests for DISM wrappers; end-to-end VM tests for installation.
- Do not declare production-ready based on a successful compile alone.

# 9. Graphify and Claude Code workflow

Before implementation:
1. Read installed Graphify skill documentation.
2. Inspect graph and relevant source files.
3. Confirm actual dependencies and current architecture.
4. Identify the smallest coherent implementation scope.

After implementation:
1. Build and test.
2. Update Graphify using the official installed skill workflow.
3. Confirm graph reflects new dependencies.
4. Update docs with implemented status and evidence.

Graphify is not a substitute for source review, tests or runtime verification. Do not invent Graphify commands. Do not commit/push.

# 10. Phased roadmap

1. Stabilize shell, navigation, project state and Wizard.
2. Complete Dashboard and localization.
3. Harden project/configuration manifest and tweak catalog model.
4. Implement source inspection for local ISO.
5. Prototype official Microsoft download provider; complete legal review for Fido-derived code.
6. Implement toolchain discovery and offline image servicing prototype.
7. Implement one safe end-to-end offline tweak and verify it.
8. Provision Welcome and Control Center packages into a test image.
9. Implement ISO build and validation.
10. Implement USB Creator and destructive-operation safeguards.
11. Implement installation handoff and deployment tests.
12. Build Welcome first-run flow and Control Center lifecycle in parallel only when Builder integration contracts are stable.

# 11. Official references

- [Fido upstream repository](https://github.com/pbatard/Fido) — PowerShell ISO discovery script; GPL-3.0-or-later.
- [Windows ADK installation](https://learn.microsoft.com/windows-hardware/get-started/adk-install).
- [DISM offline package servicing](https://learn.microsoft.com/windows-hardware/manufacture/desktop/add-or-remove-packages-offline-using-dism?view=windows-11).
- [Add/remove drivers in offline image](https://learn.microsoft.com/windows-hardware/manufacture/desktop/add-and-remove-drivers-to-an-offline-windows-image?view=windows-11).
- [Add-AppxProvisionedPackage](https://learn.microsoft.com/powershell/module/dism/add-appxprovisionedpackage).
- [Unattended Setup reference](https://learn.microsoft.com/windows-hardware/customize/desktop/unattend/).
- [OOBE configuration pass](https://learn.microsoft.com/windows-hardware/manufacture/desktop/oobesystem?view=windows-11).
- [FirstLogonCommands](https://learn.microsoft.com/windows-hardware/customize/desktop/unattend/microsoft-windows-shell-setup-firstlogoncommands).
- [WinUI 3](https://learn.microsoft.com/windows/apps/winui).
- [Windows App SDK](https://learn.microsoft.com/windows/apps/windows-app-sdk/).

Every operation must be checked against the exact Windows release, edition, architecture and servicing state. These references do not imply that every feature is supported in every deployment scenario.
