# NØVA Control Center — Product & Technical Specification

**Component:** NØVA Control Center  
**Role:** Ongoing management and maintenance application for an installed NØVA Windows system  
**Deployment:** Included/provisioned in the customized Windows image by NØVA OS Builder  
**Initial launch:** Offered by NØVA Welcome after first-run setup  
**Recommended stack:** C# / .NET 10 / WinUI 3 / Windows App SDK / MVVM  
**Status:** Planned ecosystem component; design now, implement after Builder integration contracts stabilize.

---

# 1. Mission

NØVA Control Center is the long-term command center for the installed NØVA system. It takes over after NØVA Welcome completes first-run setup.

It should help the user understand, manage and maintain the system without requiring scattered utilities or risky “one-click optimizer” scripts.

Control Center is not the ISO builder and not the first-run wizard:
- Builder prepares installation media and offline image.
- Welcome completes first-run tasks.
- Control Center manages the running system over time.

# 2. Product goals

- Show a trustworthy overview of system health and configuration.
- Manage a curated application catalog.
- Detect and guide driver updates.
- Expose NØVA profile settings and safe optimizations.
- Monitor Windows Update and security state without replacing Windows security/update mechanisms.
- Detect configuration drift from the selected NØVA baseline.
- Offer safe maintenance and recovery guidance.
- Keep a clear history of changes.
- Make every consequential action understandable, reversible where possible and auditable.

Avoid registry-cleaner gimmicks, fake “RAM boosters”, aggressive service disabling, opaque background tasks and misleading percentage scores.

# 3. Main sections

## 3.1 Overview
- Windows edition/build/activation.
- CPU/GPU/RAM/storage summary.
- Driver health.
- Windows Update status.
- Defender/Firewall/Secure Boot/TPM state where available.
- NØVA profile and configuration status.
- Pending restart and maintenance indicators.
- Last scan and last change.

All values must come from real detection. Unknown values show Unavailable.

## 3.2 Applications
- Installed app inventory.
- Curated catalog and categories.
- Install/update/uninstall where supported.
- Publisher, version, source, architecture and license.
- Update status and install history.
- Startup impact/status where supported.
- User consent for installs and removals.

Potential app categories:
- browsers;
- archive tools;
- media players;
- communication;
- gaming platforms;
- streaming/recording;
- productivity;
- hardware vendor utilities;
- development tools.

Use Windows Package Manager (`winget`) where available and appropriate, plus official vendor sources. A NØVA package catalog should be a signed, versioned manifest rather than arbitrary URLs. Do not silently install applications, bundle proprietary software without redistribution rights or elevate untrusted install scripts.

## 3.3 Drivers and devices
- Inventory device IDs, hardware IDs, provider, driver version/date and status.
- Identify missing/problem devices.
- Show available driver updates only when source and device match are reliable.
- Prefer Windows Update and official OEM/vendor sources.
- Show release notes, publisher, version, size and reboot requirement.
- Install signed drivers with user approval.
- Record old/new version and result.
- Provide rollback guidance or supported rollback where possible.

Never recommend a driver solely because its version number is higher. Validate hardware ID, OS build, architecture, OEM customization, signature and applicability. Do not use third-party driver aggregators or unsigned drivers as normal behavior.

## 3.4 Windows Update
- Show update status and pending reboot.
- Explain quality, security, feature and driver update categories.
- Provide links/actions into supported Windows Settings/update mechanisms.
- Avoid replacing Windows Update orchestration.
- Do not disable updates to improve gaming performance.
- Do not force reboot without explicit consent.
- Avoid concurrent update engines fighting over servicing state.

## 3.5 NØVA Profiles and Tweaks
The user should be able to see the profile selected in Builder and understand current settings.

Initial profile names:
- Gaming
- Gaming & Streaming
- Everyday
- Custom

Control Center may allow supported runtime changes. It must not pretend to change offline image features that require rebuilding media or reinstalling Windows.

Every tweak must define:
- stable ID and schema version;
- localized explanation;
- current detected value;
- desired baseline value;
- application method;
- supported Windows versions/editions;
- dependencies/conflicts;
- risk level;
- privilege requirements;
- verification;
- rollback/recovery;
- reboot requirement.

Categories may include:
- Gaming and performance;
- privacy and diagnostics;
- startup and background apps;
- power management;
- Windows features;
- user experience and personalization;
- network configuration;
- security posture;
- maintenance.

Do not include arbitrary “apply registry pack” features. Keep security components protected by default. Explain that performance gains are workload/hardware dependent; do not promise FPS increases without measured evidence.

# 4. NØVA System Integrity Guard

This is a core future capability of Control Center.

## 4.1 Purpose
Compare the actual installed system state against the effective NØVA configuration baseline. Detect drift caused by Windows Update, driver changes, application installers, user changes or other system events.

## 4.2 Detection model
- Load the profile/configuration manifest created by Builder and updated by Welcome.
- Query current state through dedicated read-only detectors.
- Compare only settings that have reliable detection methods.
- Classify differences:
  - compliant;
  - drift detected;
  - user override;
  - unsupported/unverifiable;
  - blocked by security/policy;
  - pending restart.
- Explain what changed and why it matters.
- Do not treat every difference as an error; users may intentionally customize their systems.

## 4.3 Remediation
- Never automatically rewrite the registry or disable services simply because a baseline differs.
- Offer a proposed repair, impact, privilege requirement and rollback.
- Require confirmation for consequential repairs.
- Prefer supported Windows APIs and documented settings.
- Preserve Windows Update, Defender, Firewall, recovery and servicing.
- Record before/after state and outcome.
- If a change is unsupported or unsafe, report it without attempting repair.

## 4.4 Monitoring
Possible triggers:
- scheduled low-frequency health scan;
- user-requested scan;
- after Windows Update/reboot;
- after driver installation;
- after a Control Center action.

Avoid constant WMI polling or a heavy resident process. Use event-driven signals where reliable and periodic reconciliation as a fallback.

# 5. Maintenance and optimization

Provide transparent, safe maintenance:
- temporary file cleanup using documented Windows storage mechanisms;
- Storage Sense guidance/integration;
- recycle bin cleanup with confirmation;
- startup app review;
- disk health and free-space overview;
- Windows component/servicing health diagnostics;
- system file integrity guidance (SFC/DISM repair workflows only with clear explanation);
- power mode and plan guidance;
- game mode and graphics preference guidance;
- restore point/recovery status where available;
- reboot and update reminders.

Do not:
- clean arbitrary registry keys;
- delete unknown system files;
- disable Defender, Firewall, Windows Update or essential services;
- stop services based on generic internet “debloat lists”;
- clear caches that contain user data without explanation;
- promise universal FPS gains;
- run stress tests or benchmarks without user initiation;
- perform destructive maintenance automatically.

# 6. Gaming and performance workspace

A useful gaming area could include:
- current GPU driver and vendor control panel status;
- Windows Game Mode status;
- per-app graphics preference links;
- power mode;
- background/startup app review;
- storage free space and game library drive health;
- overlays/capture software inventory;
- measured before/after benchmark records when the user explicitly runs a test.

Performance claims must be measurable. Do not silently change process priority, timer resolution, power settings or network stack settings. Explain trade-offs and provide undo.

# 7. Monitoring and notifications

Optional notifications:
- Windows restart required;
- important security/update status;
- low storage;
- driver/device issue;
- application update;
- configuration drift;
- failed maintenance task.

Notifications must be useful, rate-limited and user-configurable. Do not spam. Provide a history and a quiet mode.

# 8. Background architecture and privileged operations

Control Center should not run the entire application permanently as administrator.

Recommended architecture:
- WinUI 3 UI runs as the interactive user.
- A narrowly scoped Windows Service (likely .NET Worker Service) handles only system operations that genuinely require service privileges.
- UI communicates with the service through a constrained local IPC contract (named pipes are a candidate).
- Service validates caller identity, operation ID, arguments, authorization and allowed paths.
- Service exposes a finite set of typed operations, not arbitrary PowerShell/cmd execution.
- Every privileged operation is logged and auditable.
- The service has a minimal attack surface and least privilege possible.

This is a security-critical design and requires a threat model and prototype. If a service is not required for v1, keep operations user-scoped and request elevation only for individual tasks.

## Suggested modules
- `ControlCenter.App` — WinUI shell.
- `ControlCenter.Domain` — app/device/tweak/health models.
- `ControlCenter.Application` — use cases and orchestration.
- `ControlCenter.Infrastructure.Windows` — system inventory, update and settings APIs.
- `ControlCenter.Infrastructure.Packages` — winget/vendor package providers.
- `ControlCenter.Infrastructure.Drivers` — driver inventory and trusted providers.
- `ControlCenter.Infrastructure.Persistence` — SQLite/history/configuration.
- `ControlCenter.Service` — optional privileged worker service.
- `NOVA.Shared.Contracts` — versioned IPC and manifest contracts.

# 9. Frameworks, libraries and tools

## Recommended baseline
- C# / .NET 10.
- WinUI 3 / Windows App SDK.
- XAML / MVVM.
- CommunityToolkit.Mvvm.
- Microsoft.Extensions.DependencyInjection.
- Microsoft.Extensions.Hosting for service/worker composition.
- Microsoft.Data.Sqlite for history and inventory snapshots if useful.
- System.Text.Json for profile/manifest contracts.
- HttpClientFactory for network provider calls.
- Serilog candidate for structured logs.
- Windows APIs, WMI/CIM, SetupAPI, Configuration Manager APIs, Windows Update interfaces where appropriate.
- Windows Package Manager (`winget`) for supported application package workflows.
- PnPUtil / supported Windows driver APIs for appropriate driver operations.
- Graphify for project dependency graph.

Do not adopt all packages by default. Confirm current maintenance, license, Windows support, architecture, packaging and dependency footprint. Prefer built-in Windows APIs when they are sufficient.

## App updates
Evaluate:
- MSIX/App Installer update model for packaged apps;
- signed MSI/EXE + a maintained updater for unpackaged distribution;
- Windows App SDK deployment/runtime dependencies.

Velopack is a possible candidate for unpackaged app update delivery, not a default decision. Prototype install/update/rollback and verify licensing and security before selecting. Do not build an insecure self-updater that downloads and runs arbitrary binaries.

# 10. Data, persistence and history

Persist:
- system inventory snapshots (avoid unnecessary serial/unique identifiers);
- active NØVA profile and overrides;
- tweak baseline and detected state;
- app catalog and installed-app inventory;
- driver inventory and install history;
- maintenance operations;
- Integrity Guard findings;
- user preferences and notification settings;
- logs references.

Use SQLite for queryable history/state; JSON for portable profile/manifest exchange. Version all contracts and migrate safely. Protect data with appropriate ACLs. Do not store credentials or product keys.

# 11. Localization and design

- `cs-CZ` default;
- `sk-SK`;
- `en-US` fallback.
- All user-facing strings localized, including app catalog descriptions, driver status, tweak descriptions, errors, service messages and notifications.
- Cosmic Graphite identity, Exo 2, restrained purple/silver accents.
- Clear dashboard, consistent cards and navigation.
- Accessible contrast, keyboard navigation and screen reader support.
- No fake gauges, arbitrary “health score” or decorative performance percentages.

# 12. Security and privacy

- Least privilege and narrow privileged service.
- Authenticated/authorized local IPC.
- Signed installers and driver packages.
- Trusted package sources and publisher verification.
- No arbitrary command execution through UI or remote manifest.
- No hidden telemetry or hardware inventory upload.
- Clear consent before third-party application installs or system modifications.
- Log operation IDs, outcomes and errors, but redact secrets and unnecessary identifiers.
- Keep Defender, Firewall and Windows Update enabled.
- Use secure update verification and rollback.
- Threat-model service IPC, package updates, local manifest tampering and privilege escalation.

# 13. Testing

- Clean Windows 11 Pro install from Builder output.
- Welcome handoff and profile import.
- Multiple user accounts and standard/admin behavior.
- Package update and rollback.
- App install/uninstall and source validation.
- Driver detection and safe matching.
- No network / transient failure.
- Windows Update pending reboot.
- Drift detection after update and after user override.
- Repair approval and rollback.
- Service unavailable / IPC invalid caller / malformed request.
- Localization all languages.
- Performance impact of background monitoring.
- Privacy audit of logs and local data.

# 14. Graphify and development workflow

Read the installed Graphify skill and use its supported workflow to understand and refresh relationships among Control Center UI, ViewModels, services, privileged worker, IPC contracts, package providers, driver providers, tweak catalog and persistence.

Graphify is not a substitute for security review, tests or source inspection. Do not invent commands. Do not commit/push.

# 15. Open decisions

- Whether Control Center needs a Windows Service in v1.
- Exact IPC mechanism and threat model.
- MSIX vs unpackaged app distribution/update strategy.
- Driver catalog source and update policy.
- Whether winget is the primary app backend or one provider among several.
- Exact list of supported runtime tweaks.
- Integrity Guard scan cadence and event sources.
- Which operations can be safely auto-remediated (default should be none without user approval).
- How Builder and Welcome update the profile baseline after user choices.
