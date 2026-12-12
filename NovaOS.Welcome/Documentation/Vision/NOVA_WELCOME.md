# NØVA Welcome — Product & Technical Specification

**Component:** NØVA Welcome  
**Role:** First-run setup orchestrator for a freshly installed NØVA Windows system  
**Deployment:** Included/provisioned in the customized Windows image by NØVA OS Builder  
**Launch timing:** After Windows Setup and OOBE, in the first user session  
**Recommended stack:** C# / .NET 10 / WinUI 3 / Windows App SDK / MVVM  
**Status:** Planned ecosystem component; validate packaging and first-logon bootstrap on target Windows builds.

---

# 1. Mission

NØVA Welcome is the first NØVA application the user encounters after installing the customized Windows image. Its job is to complete the transition from “Windows has been installed” to “the computer is ready for everyday use”.

The Builder prepares as much as safely possible offline. Welcome handles the remaining tasks that require a running Windows installation, a real user session, detected hardware, network connectivity or user consent.

Welcome is a **first-run orchestrator**, not the long-term control panel. It should be helpful, transparent, resumable and finite. Once its required first-run work is complete, it hands the user over to NØVA Control Center.

# 2. Lifecycle and launch timing

## 2.1 Important Windows startup sequence

Windows Setup and OOBE happen before the normal desktop shell and user application session. Do not assume a normal WinUI desktop app can run during OOBE simply because its package is present in the image.

Expected lifecycle:
1. Builder provisions Welcome and Control Center into the offline Windows image and writes supported setup configuration.
2. Windows Setup installs the image.
3. Windows applies supported `specialize` and `oobeSystem` settings.
4. User completes Windows OOBE.
5. User enters the first normal desktop session.
6. A tested first-logon bootstrap mechanism starts NØVA Welcome.
7. Welcome reads the NØVA deployment manifest and performs first-run tasks.
8. Welcome records completion and launches/offers Control Center.

## 2.2 Launch mechanism — to validate

Candidate mechanisms:
- Windows Setup `FirstLogonCommands` to start a small, signed bootstrapper or a known executable after the first user logon;
- a scheduled task registered during a supported setup pass, configured for the intended first interactive logon;
- a startup registration created by the bootstrapper, with a durable one-time marker and explicit retry policy.

Prototype these on the exact Windows 11 Pro builds and user account types targeted. Verify:
- whether OOBE has completed;
- whether a desktop/user session exists;
- whether the app package is registered for the user;
- whether Windows App SDK runtime dependencies are available;
- elevation/UAC behavior;
- behavior for standard vs administrator account;
- restart/resume behavior;
- whether the app launches once and does not loop forever.

Do not replace Explorer, set a custom shell, patch Winlogon/Credential Provider or use unsupported OOBE hacks. `FirstLogonCommands` is a documented first-logon mechanism, but its exact behavior and elevation depend on account/UAC conditions. Do not assume it grants unrestricted administrator rights.

# 3. Core user experience

The Welcome experience should be a guided sequence, not a wall of technical controls.

Suggested stages:
1. Welcome and installation summary.
2. Confirm region, language and basic preferences not already resolved in OOBE.
3. Hardware and system readiness scan.
4. Network connectivity and driver status.
5. Essential driver setup.
6. Windows activation/update status and recommended next steps.
7. NØVA profile first-run tasks.
8. Optional applications and utilities.
9. Privacy and personalization choices.
10. Final readiness summary and handoff to Control Center.

Do not ask again for information already collected by Windows OOBE or stored in the Builder manifest unless it needs confirmation.

# 4. Inputs from Builder

Welcome must consume a versioned, validated deployment manifest staged by Builder. Suggested content:
- manifest schema version;
- Builder version;
- Windows source/build/edition/architecture/language;
- project ID and build ID;
- selected profile and profile version;
- effective configuration selections;
- offline operations actually completed;
- settings intentionally deferred to first run;
- post-install tasks;
- Welcome and Control Center package IDs/versions/hashes;
- branding/theme identifiers;
- compatibility warnings;
- timestamp and integrity metadata.

Do not trust arbitrary unvalidated JSON. Validate schema, version, paths and allowed operation IDs. Do not put product keys, passwords, tokens or secrets in the manifest.

Welcome should distinguish:
- completed offline changes;
- pending first-run tasks;
- optional recommendations;
- unsupported/skipped actions;
- actions that failed and can be retried.

# 5. Hardware detection and readiness

Welcome runs on the actual target PC, so it can discover real hardware after installation.

Detect, where available:
- Windows edition/build/architecture and activation state;
- CPU model, cores, instruction set capabilities;
- GPU model(s), driver provider/version and dedicated memory;
- physical RAM;
- motherboard/system model and BIOS/UEFI;
- storage devices, volumes, free space and device types;
- network adapters, connectivity and driver state;
- audio devices;
- chipset/system devices;
- display resolution/refresh rate;
- TPM and Secure Boot status;
- battery/power capabilities for laptops;
- device manager problem codes where accessible.

Use supported Windows APIs/WMI/CIM/SetupAPI carefully. Avoid excessive polling and avoid administrator requirement for basic read-only detection. Show “Unavailable” rather than guessing. Keep hardware detection modular and test on desktops, laptops, multi-GPU and virtual machines.

# 6. Driver strategy

Driver installation is one of Welcome's most important responsibilities, but also one of the riskiest. Use a layered strategy.

## 6.1 Offline drivers already included by Builder
Builder may inject curated signed INF packages into the offline image for:
- storage controller drivers required for installation/boot;
- network drivers required to get online;
- chipset/system drivers where a stable package is available and the target hardware is known;
- specific device families when the user explicitly targets a hardware model.

These drivers are already in the driver store and Plug and Play associates them at boot. Welcome should detect them and not reinstall blindly.

## 6.2 Runtime driver installation
For vendor packages that require a running OS, Welcome can:
- detect missing/problem devices;
- identify hardware vendor/device IDs;
- query trusted Microsoft or OEM driver sources;
- download signed packages from official sources;
- validate publisher/signature and package identity;
- show version, source, device match and reboot requirement;
- create a restore/recovery checkpoint where supported and appropriate;
- install using a documented vendor-supported silent interface or Windows driver APIs;
- verify resulting device driver version and device status;
- log outcome and offer rollback/recovery guidance.

Preferred sources:
1. Windows Update / Microsoft Update where appropriate;
2. official PC/motherboard/OEM support channels;
3. official GPU vendor channels (NVIDIA, AMD, Intel) for applicable devices;
4. user-provided signed packages.

Never download drivers from generic driver-download aggregators. Never install unsigned drivers by default. Never use `/ForceUnsigned` as a normal product behavior. Never install every available driver simply because it is newer. Driver matching must use hardware IDs, supported OS, architecture, OEM customization and package applicability.

A driver database/provider may be a future subsystem, but its source, licensing, freshness and security model must be established before adoption.

## 6.3 Driver installation boundaries
- INF driver packages may be injected offline with DISM.
- Arbitrary EXE installers usually require a running OS and belong in Welcome/Control Center.
- GPU vendor suites, audio control panels and peripheral utilities may have their own licensing, user choices and reboot requirements.
- Do not bundle proprietary drivers or redistribute vendor installers without license review.

# 7. First-run configuration

Welcome applies only tasks deliberately classified for first-run/runtime execution. Examples:
- user-specific preferences;
- supported per-user settings;
- display/audio preference guidance;
- power plan choices with clear descriptions;
- privacy choices and supported diagnostic options;
- optional startup preferences;
- selected application installation;
- first-run configuration of NØVA Control Center;
- completion of deferred profile tasks.

Every operation should have:
- stable task ID;
- localized description and consequence;
- required privilege;
- detection method;
- execution method;
- success/failure verification;
- retry policy;
- rollback/undo path where possible;
- reboot requirement;
- whether user confirmation is mandatory.

Do not duplicate offline work. Read the deployment manifest and detect actual system state before acting.

# 8. Application installation

Welcome can offer a curated set of applications selected by profile or user choice:
- browser;
- archive utility;
- media player;
- communication tools;
- gaming clients;
- streaming/recording tools;
- hardware vendor utilities;
- productivity tools.

The exact catalog is a product decision and must not be hardcoded as a random list of download URLs.

Recommended package source strategy:
- Windows Package Manager (`winget`) where available and appropriate;
- official vendor download/API endpoints;
- signed NØVA-maintained package manifest with package ID, publisher, version policy, architecture, installer type, hash/signature expectations, license/consent and uninstall metadata.

Do not silently install third-party applications. Show publisher, purpose, size where available, license/terms and whether the app is optional. Avoid repackaging or redistributing proprietary installers without permission. Do not run untrusted package scripts with elevated privileges.

# 9. Windows Update, activation and security

Welcome should report:
- activation state (without exposing product keys);
- Windows Update status and pending restart;
- Defender status;
- Firewall status;
- Secure Boot/TPM where available;
- missing critical updates or driver status where reliable.

Do not replace Windows Update or disable it. Avoid running multiple competing update mechanisms at once. Let Windows Update own normal Windows quality/security updates. Welcome can guide the user to update and report status, but should not force a restart without explicit consent.

# 10. Handoff to Control Center

At completion:
- persist first-run task results;
- record completed/deferred/failed tasks;
- write a versioned first-run report;
- set a durable `WelcomeCompleted` state;
- prevent repeated full Welcome launches;
- offer “Open NØVA Control Center”;
- leave a resumable state if the user closes Welcome early.

Control Center should import the handoff state and show unresolved tasks without re-running them automatically.

Welcome may remain available from Control Center as a read-only setup summary or a controlled “re-run setup assistant” mode, but it should not reset completed operations by default.

# 11. Technical architecture

Recommended logical modules:
- `Welcome.App` — WinUI 3 shell and views.
- `Welcome.Domain` — first-run task model, state and policies.
- `Welcome.Application` — orchestration/use cases.
- `Welcome.Infrastructure.Windows` — hardware, device, activation, update and OS APIs.
- `Welcome.Infrastructure.Drivers` — source providers, package verification and installation.
- `Welcome.Infrastructure.Packages` — application catalog and package execution.
- `Welcome.Infrastructure.Persistence` — first-run state and reports.
- `NOVA.Shared.Contracts` — deployment manifest, task result and app handoff contracts.
- `NOVA.Shared.Localization` — shared resource conventions if appropriate.

Key services:
- `IDeploymentManifestReader`
- `IHardwareInventoryService`
- `IDeviceHealthService`
- `INetworkReadinessService`
- `IDriverCatalogProvider`
- `IDriverVerificationService`
- `IDriverInstallService`
- `IApplicationCatalogService`
- `IApplicationInstallService`
- `IFirstRunTaskOrchestrator`
- `IWindowsUpdateStatusService`
- `IActivationStatusService`
- `IFirstRunStateStore`
- `IWelcomeHandoffService`.

# 12. Frameworks, libraries and tools

## Recommended baseline
- C# / .NET 10.
- WinUI 3 / Windows App SDK.
- XAML and MVVM.
- CommunityToolkit.Mvvm.
- Microsoft.Extensions.DependencyInjection and optionally Hosting.
- System.Text.Json for manifests and task state.
- Microsoft.Data.Sqlite only if local history/task querying justifies a database.
- HttpClientFactory for network operations.
- Serilog candidate for structured logs.
- Windows APIs: WMI/CIM, SetupAPI, Configuration Manager APIs, Windows Update APIs/COM where appropriate, Authenticode/signature verification and device installation APIs.

## Driver/package tooling
- DISM for offline INF driver injection in Builder, not Welcome.
- PnPUtil for supported online driver package operations where appropriate.
- Windows Update/Windows Update Agent mechanisms for supported update workflows.
- winget for app catalog execution where installed/available and its terms/sources are acceptable.
- Do not assume a vendor installer has a universal silent switch. Use vendor documentation.

Dependencies are candidates until verified. Avoid a giant dependency bundle. Keep driver and package providers replaceable.

# 13. UI, accessibility and localization

Use NØVA Cosmic Graphite visual identity and Exo 2 typography. Keep the Welcome flow calm and clear:
- progress and current step;
- estimated work only when meaningful;
- clear skip/defer actions for optional tasks;
- visible restart requirements;
- no hidden destructive actions;
- accessible keyboard navigation, focus, contrast and screen-reader labels.

Languages:
- `cs-CZ` default;
- `sk-SK`;
- `en-US` fallback.

All XAML, ViewModel, validation, task descriptions, driver messages and errors must be localized. Do not expose raw task IDs or resource keys.

# 14. Security and reliability

- Least privilege; elevate only a specific operation that needs it.
- Never create a general-purpose elevated command runner.
- Verify package signatures and publisher identity.
- Restrict package catalogs to trusted providers.
- Validate hardware ID matches before driver installation.
- Require confirmation for optional apps, driver suites, restarts and consequential changes.
- Avoid disabling Defender/Firewall/Windows Update.
- Do not collect personal files or credentials.
- Do not send hardware inventory to remote services without clear disclosure and consent.
- Store logs locally with retention limits and redact tokens/serials where unnecessary.
- Resume safely after reboot or app crash.
- Do not repeat completed tasks unless the user explicitly requests it.

# 15. Testing strategy

Test on clean Windows 11 Pro VMs and physical systems:
- first-logon launch after OOBE;
- standard and administrator user;
- app package provisioned for new user;
- missing network driver/offline system;
- multi-GPU and common hardware;
- no driver match;
- invalid/unsigned driver;
- interrupted download;
- driver install failure/reboot;
- app package dependency failure;
- Welcome closed halfway through;
- reboot during task;
- duplicate launch prevention;
- localization all three languages;
- handoff to Control Center and task-state consistency.

# 16. Graphify and development workflow

Read the installed Graphify skill before using it. Use Graphify to understand links between Welcome views, ViewModels, task orchestration, hardware/driver providers, shared contracts and persistence. Refresh the graph after meaningful changes through the supported skill workflow.

Graphify does not prove runtime correctness. Build, test and verify the first-run lifecycle. Do not invent commands. Do not commit/push.

# 17. Open decisions and prototypes

- Exact MSIX vs MSI/EXE packaging and first-logon launch method.
- Whether Welcome is provisioned for all users as MSIX or installed by a signed bootstrapper.
- Exact driver catalog sources and update policy.
- Whether driver installation is in Welcome v1 or initially only detection + links to OEM support.
- Whether app installation uses winget directly or a NØVA curated manifest over winget.
- How to handle standard-user accounts and elevation securely.
- Which first-run tasks are mandatory, optional or deferred.
- Whether Welcome can be reopened in a limited mode after completion.

These require prototypes and security review, not assumptions.
