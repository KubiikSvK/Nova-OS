# NØVA OS Builder — Product, Workflow & Implementation Blueprint

**Product:** NØVA OS™  
**Application:** NØVA OS Builder  
**Primary target:** Windows 11 Pro x64 (Intel/AMD)  
**Technology baseline:** Rust + GPUI (Builder); NØVA Welcome remains a separate C# / WinUI 3 application  
**Document status:** Accepted target blueprint; implementation has not been implied by this document  
**Blueprint revision:** 1.1 — 28 December 2026

This document replaces the previous Builder workflow blueprint in this package. It records the product decisions and implementation sequence agreed for the next Builder development phase. It is a target specification, not evidence that a feature is already implemented.

---

## 1. Mission and responsibility boundary

NØVA OS Builder prepares a genuine Microsoft Windows installation source and produces a customized, validated NØVA OS installation medium. Its core responsibility is offline Windows image preparation and media creation.

Builder must keep a clear boundary between:

- **Builder / ISO Layer:** source acquisition and inspection, supported offline image changes, installation-media branding, NØVA Welcome payload integration, ISO assembly and validation.
- **NØVA Welcome:** first-run configuration after the standard Microsoft Windows OOBE, including post-install system configuration, shell experience, hardware/driver handling, optional manufacturer utilities, runtimes and user-selected applications.
- **NØVA Control Center:** optional ongoing management after installation.

Builder must not absorb work that requires a running installed Windows system or an interactive user session. It must record what was applied offline and what is handed to Welcome.

## 2. Fixed product scope

### 2.1 Windows target

- The initial target is **Windows 11 Pro x64** for conventional Intel and AMD PCs.
- Windows 11 ARM64 uses separate installation media and is outside this initial target. Do not mix ARM64 images into the x64 workflow.
- Downloaded Windows media may contain multiple editions. Edition selection is performed after source inspection, not by pretending the downloaded ISO is already Pro-only.
- The final installation image and installation selection must contain/use Windows 11 Pro only.

### 2.2 Source choices

The user can either:

1. Select an existing local Windows ISO; or
2. Download Windows through official Microsoft infrastructure.

For the integrated download experience:

- Offer the supported Windows release and language choices.
- The Builder UI initially supports Czech (`cs-CZ`), Slovak (`sk-SK`) and English (`en-US`).
- The UI may preselect its language based on the host Windows language, but the user can change it.
- The user selects the ISO language. Do not ask the user to select Home/Pro/Enterprise during download when the source is multi-edition.
- Save Builder-downloaded ISO files in the user's Downloads folder by default.
- Show truthful download percentage, transferred data, speed and progress where available.
- Use official Microsoft infrastructure only. Fido is a reference for the discovery/selection experience; any code reuse or adaptation requires a separate GPL-3.0 license compatibility review.

### 2.3 Source integrity and suitability

Both source paths converge on the same inspection and validation flow.

- Inspect the ISO and its WIM/ESD metadata using supported tooling.
- Discover edition indexes, architecture, language, build and image metadata.
- Confirm that Windows 11 Pro is present and suitable for the x64 target.
- Calculate SHA-256 for identification and reproducibility.
- Compare against a trusted Microsoft reference hash only when such a reference is actually available.
- If no trusted Microsoft hash is available, explicitly report that authenticity/integrity could not be verified against an original Microsoft reference. Do not label the ISO Microsoft-verified merely because a hash was calculated.
- If a trusted reference exists and the hash mismatches, mark the source invalid. For a Builder-downloaded ISO, delete the failed download before retrying. Never delete a user-supplied ISO.
- If DISM cannot confirm that Windows 11 Pro is present, offer a retry/download path or cancel. Do not proceed with an unverified edition.
- On cancellation, detach mounted images, clean temporary files and, for Builder-downloaded media only, ask whether the downloaded ISO should also be deleted.

## 3. User-facing Builder workflow

The user-facing Wizard remains organized into four logical stages. Internal processing can have more detailed substeps.

### Stage 1 — Windows Source

Select or download the source, choose its language where applicable, inspect it, report its integrity state and confirm Windows 11 Pro x64 availability.

### Stage 2 — Windows Configuration

Configure supported Windows image tweaks and customization options directly. **Builder does not define, select or resolve NØVA user-experience profiles.** Each option must explain its effect, default, compatibility implications and application phase (offline or post-installation). The Modern/Classic Desktop Experience choice belongs exclusively to NØVA Welcome and is made on the installed system after standard Microsoft OOBE.

### Stage 3 — Build & Deployment

Prepare the offline image, apply the selected changes, integrate the Welcome payload, assemble the ISO and optionally create bootable USB media when that capability is available.

### Stage 4 — Completion

Show the actual source, configuration, completed operations, warnings, output path, hash and validation results. Never show success unless the output exists and required validation passed. Do not claim that Windows itself has been installed when only installation media was created.

## 4. Accepted offline customization scope

All changes must be technically supported for the detected Windows image and verified on the target Windows 11 Pro build. Do not invent tweaks, registry values, DISM switches or component-removal capabilities.

### 4.1 Debloat

Debloat is an accepted part of the ISO customization pipeline. Remove only selected, genuinely unnecessary consumer applications/packages where the removal is supported and their dependencies are understood.

Examples previously identified for evaluation include OneDrive, Teams Personal/Chat, Bing-related consumer components, Copilot and Clipchamp. These are candidates, not a blanket instruction to remove every similarly named package.

Keep Windows Store, Defender, Firewall, Windows Update, Xbox gaming infrastructure and required system dependencies. Distinguish provisioned APPX/MSIX packages, Windows Features/Capabilities, CBS packages and Win32 applications; they do not share one removal mechanism. Never remove a component solely because its name looks unnecessary.

### 4.2 Unattend & OOBE

Use `Autounattend.xml` / `Unattend.xml` for supported Windows Setup automation and unattended configuration.

The agreed scope is intentionally narrow:

- Configure the required offline installation/setup behavior.
- Apply only the agreed telemetry-related setup setting where it is supported and verified.
- Do not pre-fill language, region, keyboard layout or time zone. Leave these choices to the standard Microsoft OOBE.
- Do not bypass or replace the standard Microsoft OOBE. NØVA Welcome follows it.

Unattend configuration and broader offline Windows policies are separate responsibilities. Do not put every privacy or system tweak into the answer file merely because it is XML.

### 4.3 Offline Windows Configuration

Apply supported offline configuration to the mounted Windows image. Classify each setting by its real scope:

- Machine-wide policy/settings in the offline system hive.
- Default-user settings in the actual default user profile hive, when appropriate.
- Settings that cannot be reliably applied offline and must be applied by Welcome after sign-in.

Do not confuse the system `Windows\System32\Config\DEFAULT` hive with the default user's `Users\Default\NTUSER.DAT`. Validate every registry location and policy against the exact Windows 11 Pro build. A registry value existing is not proof that Windows honors it.

The accepted Privacy Baseline 1.0 areas are:

1. Advertising ID.
2. Tailored Experiences.
3. Activity History.
4. Feedback Notifications.
5. Diagnostic Data.
6. Start Recommendations.
7. Search Integration.
8. App Privacy.

App Privacy is intentionally left user-controlled; do not globally disable camera, microphone, location or other app permissions. Reduce optional diagnostics only where supported. Do not promise zero telemetry or zero Microsoft service communication. Preserve Defender, Firewall, Windows Update, Store, servicing and required dependencies.

Other agreed Offline Windows Configuration categories are Advertising, Consumer Features, Windows Experience and Network Defaults. Apply only specific, verified, reversible settings with a practical benefit. Do not add arbitrary performance/FPS registry tweaks.

### 4.4 Compatibility tweaks — optional TPM / Secure Boot / CPU requirements bypass

Place compatibility bypass options inside the Builder's Tweaks experience as a distinct, clearly labeled optional category, separate from ordinary System Tweaks.

- Default state: **off**.
- User must explicitly opt in.
- Explain that the target hardware is unsupported and that compatibility, servicing/update availability, reliability and application/anti-cheat behavior may be affected.
- Do not automatically enable bypass on supported hardware.
- Do not present bypass as a performance optimization or as a normal requirement for NØVA OS.

### 4.5 NØVA installation branding

Use the NØVA visual identity: Graphite Black, Deep Cosmic Purple, restrained Violet Accent and Silver. The intended installation aesthetic is the supplied dark graphite/purple reference with subtle accents and clean typography.

For Windows Setup itself:

- Retain the original Microsoft Windows Setup workflow and interface.
- Apply only branding/customization that is technically supported and safe for the relevant Windows Setup/WinPE version.
- Use supported OEM/deployment mechanisms and assets where available.
- Do not create a custom installer frontend in this phase.
- Do not patch protected Windows binaries, Setup binaries, system DLLs or boot resources for cosmetic effects.
- Do not promise that every Setup screen can be recolored or replaced. Document the exact supported scope and leave unsupported screens unchanged.

The full NØVA visual experience is delivered by NØVA Welcome and the installed-system branding, not by destabilizing Windows Setup.

### 4.6 Edition Reduction

The output must contain Windows 11 Pro only.

- Inspect source image indexes before modification.
- Select the confirmed Windows 11 Pro image for x64.
- Produce an installation image/media whose supported setup metadata references only the Pro edition.
- Remove other editions from the resulting installation source where technically supported.
- Validate image metadata and actual setup behavior after reduction.
- Do not treat x64 and ARM64 as editions within one image; ARM64 is a separate media/architecture target and is out of scope here.

## 5. Updates Integration

Updates Integration is an automatic Builder stage. The goal is to create an installation image that includes all **currently relevant and applicable** Windows updates for the detected release/build, rather than only the original ISO baseline.

Consider, as applicable to the exact Windows release:

- Latest applicable cumulative update (LCU).
- Required servicing stack update (SSU), when it is separate and required.
- Applicable .NET cumulative updates.
- Other currently applicable Windows component/servicing updates required for a properly serviced image.
- Setup-related updates only when relevant to the source and supported servicing path.

Do not install every historical update one by one. Superseded updates should not be integrated when a current cumulative package replaces them. Resolve prerequisites and applicability using authoritative Microsoft update metadata/catalog information. Verify package signatures/source, DISM servicing results and resulting image build/state. Do not mix third-party applications or vendor drivers into this stage.

## 6. Driver policy

There is **no standard custom Driver Integration phase** in Builder.

- Preserve the original Microsoft-provided driver set in the source media/image.
- Do not add NVIDIA, AMD, Intel or OEM driver packages to the ISO by default.
- Let Windows use its inbox drivers and Windows Update after installation.
- NØVA Welcome handles post-install hardware detection and any driver actions that are actually needed.
- Only consider adding a specific driver to installation media if a demonstrated setup-critical issue requires it (for example, Windows Setup cannot access the target storage controller). Such an exception must be explicit, narrowly scoped and validated; it is not a general driver bundle feature.

## 7. Recovery Validation

Preserve Windows Recovery Environment (WinRE). Do not debloat, replace or modify recovery components without a concrete supported requirement.

Validate that the image/media retains the expected recovery configuration and that the installed system can register and use WinRE. Test recovery-related behavior in a VM, including access to recovery/advanced startup and relevant repair options. A successful ISO build alone does not prove WinRE works.

## 8. NØVA Welcome integration

NØVA Welcome is a separate post-installation product, but its launch payload and bootstrap are carried on the installation ISO.

### 8.1 Application shape

- NØVA Welcome is delivered as a self-contained executable/application package, not as a collection of PowerShell scripts pretending to be the user interface.
- The UI is a dedicated C# / WinUI 3 fullscreen experience designed to feel like a natural continuation of Microsoft OOBE, using NØVA branding.
- PowerShell is the execution layer for supported system configuration tasks.
- A Welcome orchestrator coordinates ordered tasks, progress, errors, retries and logs.
- The bootstrap is a small launch/update handoff component. It must not contain the product's business logic.
- Package the executable and all required runtime/application dependencies so the fresh Windows installation does not depend on a preinstalled .NET runtime. The exact WinUI/Windows App SDK deployment packaging must be verified during implementation.

### 8.2 ISO placement and launch handoff

- Include the Welcome payload and bootstrap in a dedicated folder on the ISO, outside `install.wim`.
- Use supported Setup/Unattend mechanisms to arrange launch after standard Microsoft OOBE completes.
- The target experience is an immediate transition into NØVA Welcome without first presenting the ordinary Windows desktop.
- Do not launch the GUI directly from `SetupComplete.cmd`; it runs as SYSTEM and is not the appropriate interactive user-session host.
- The handoff must launch in the interactive user session, with correct permissions and a reliable recovery/manual launch path.
- The exact trigger/first-logon mechanism is a technical implementation item and must be proven in a clean VM before being treated as complete. Do not claim the no-desktop transition works until tested.

### 8.3 Responsibility boundary

Welcome performs post-install tasks such as system post-install tweaks, Desktop Experience selection and branding, hardware/driver detection, optional manufacturer companion applications, runtime libraries and user-selected applications. Those tasks do not belong in the offline Builder pipeline unless a specific prerequisite must be prepared in the image.

### 8.4 Desktop Experience — Welcome-owned

The Desktop Experience decision is owned by NØVA Welcome, not Builder. It is a single user-facing choice with two clearly defined outcomes:

- **Classic Experience:** retain the standard Windows desktop shell, Windows Explorer and Windows Task Manager.
- **Modern Experience:** install and configure RustyFiles as the desktop shell/file-management experience and HyperTask as the task manager. These two components form one coordinated experience; do not expose them as unrelated independent profile choices.

The selected experience must not create a single point of failure. Welcome must preserve a reliable recovery path to the standard Windows shell and Task Manager if Modern Experience installation, startup, update or configuration fails. Explorer recovery must remain possible even if RustyFiles is unavailable or misconfigured. A failure of either Modern component must be handled explicitly; do not leave the user with an unusable desktop or task-management path.

Builder's responsibility is limited to carrying the Welcome bootstrap/payload and any non-product-specific prerequisites required for first launch. Builder must not select the Desktop Experience, bake RustyFiles or HyperTask into the Windows image, or treat Modern/Classic as Builder profiles.

### 8.5 Modern Experience provisioning and trust

Modern Experience components are provisioned by Welcome after installation, not embedded in the installation ISO or `install.wim`.

- Retrieve pinned, explicitly versioned release artifacts from their configured GitHub release sources.
- Verify the expected cryptographic hash and, where provided and supported, the artifact signature before execution or installation.
- Do not use `IRM | IEX` (or equivalent download-and-execute pipelines) as the primary installation path.
- Use PowerShell as a controlled execution layer after artifact verification. Keep acquisition, verification, installation, configuration and activation as distinct logged steps.
- Provisioning must be idempotent: rerunning it must detect the current state and avoid corrupting or unnecessarily reinstalling a valid installation.
- Record component versions, artifact identity, verification results, actions and errors in logs.
- Verify that each component actually installed and starts/configures as expected before declaring Modern Experience active.
- On failure, stop activation, report the failed component and preserve or restore a usable Classic/Explorer desktop. Provide a recovery/rollback path rather than leaving a partially activated Modern Experience.
- RustyFiles configuration must use its supported configuration mechanism, including `settings.toml` and `RUSTYFILES_CONFIG_DIR` where applicable. Do not invent undocumented configuration keys or paths.
- Keep artifact repository coordinates, pinned versions and expected hashes/signatures in maintained release metadata; do not silently follow a moving `latest` release.

The exact GitHub repositories, release versions, hashes, signature availability and supported RustyFiles/HyperTask configuration details must be confirmed from their authoritative project releases/documentation during implementation. This blueprint does not invent those values.

## 9. ISO Assembly Engine

The ISO Assembly Engine combines the validated modified source and the Welcome payload into a new installation ISO.

- Never overwrite the original ISO.
- Preserve required Microsoft setup/boot files and the supported boot configurations present in the source.
- Preserve the intended UEFI boot workflow; retain legacy boot support only where present and deliberately validated in the source.
- Include the NØVA Welcome payload/bootstrap outside `install.wim`.
- Ensure Setup metadata, WIM/ESD references, boot files and edition reduction remain consistent.
- Generate a new output file at the chosen destination.
- Calculate the output SHA-256 and record the build manifest.
- Do not report success until the output exists and structural/boot validation succeeds.

## 10. Final Validation

Final Validation is a required final Builder phase. A build must fail validation if a mandatory check fails; warnings and unavailable checks must be reported honestly.

Required validation areas:

1. **ISO integrity and structure:** output exists, is readable, expected files and image metadata are present, and hash is calculated.
2. **Boot validation:** boot the media in UEFI VM configuration.
3. **Windows installation:** complete a clean Windows 11 Pro x64 installation in a VM.
4. **Welcome handoff:** standard Microsoft OOBE completes and NØVA Welcome launches automatically in the interactive user session, without an ordinary desktop appearing first.
5. **System validation:** verify Windows Update, Defender, Firewall, Microsoft Store and essential servicing behavior remain functional.
6. **Recovery validation:** confirm WinRE is present and usable.
7. **Compatibility coverage:** run repeatable VM tests with identical host-provided virtual hardware for baseline and NØVA comparisons. Record limitations; do not claim universal hardware compatibility based on VM tests.

The build report must distinguish passed, failed, warning and not-tested checks. Do not convert an untested check into a pass.

## 11. Builder Core and implementation sequence

Implementation begins only after the accepted blueprint is established. The agreed development order is:

1. **Builder Core** — establish the reliable Rust + GPUI application/build foundation: orchestration boundaries, operation state, progress, cancellation, structured errors, workspace ownership, cleanup/recovery, build manifest/history and prerequisite/tool detection. Keep servicing logic out of UI code-behind.
2. **Windows Source** — implement local ISO selection, official Microsoft download path, source inspection, trusted-hash semantics and Windows 11 Pro x64 suitability checks.
3. **Image Processing Pipeline** — implement the agreed offline operations in a controlled sequence: Debloat; Unattend & OOBE; Offline Windows Configuration and Privacy Baseline 1.0; supported NØVA Installation Branding; optional Compatibility Tweaks; Edition Reduction to Windows 11 Pro.
4. **Updates Integration** — resolve and integrate all currently relevant applicable updates for the source build.
5. **Welcome Integration** — package the self-contained Welcome application and bootstrap outside `install.wim`, then implement and prove the interactive-session handoff after Microsoft OOBE.
6. **ISO Assembly Engine** — rebuild the final bootable ISO without modifying the source.
7. **Final Validation** — automate structural checks and execute clean-install, handoff, servicing and recovery tests in VMs.

Driver Integration is deliberately omitted from the standard sequence. Recovery Validation is a required validation responsibility and must be exercised during final testing. Do not start a custom Windows Setup frontend project; it was explicitly rejected in favor of retaining Microsoft Setup and applying only supported branding.

## 12. Architecture and engineering requirements

Use distinct services with explicit contracts and responsibilities. Builder is implemented in Rust with GPUI; shared reusable functionality belongs in the appropriate Rust crates. NØVA Welcome remains a separate C# / WinUI 3 application with its own implementation boundary. Names are conceptual until checked against the current repository:

- Windows source/download provider.
- Source inspection and integrity validator.
- Explicit Windows customization selection/validation service (no NØVA profile resolver and no Desktop Experience selection in Builder).
- Offline image servicing pipeline.
- Debloat/package handler.
- Unattend generator/validator.
- Offline registry/policy configurator and offline hive manager.
- Supported installation branding handler.
- Edition reduction handler.
- Update applicability/resolution and DISM integration handler.
- Welcome payload/launch handoff packager.
- ISO assembly engine.
- Final validation suite.
- Build manifest/history and workspace lifecycle manager.

Requirements:

- Keep long-running work asynchronous and cancellable.
- Report real progress; do not fabricate percentages or completion states.
- Use structured process invocation, not shell-concatenated command strings.
- Validate paths, inputs, source metadata, package applicability and tool versions.
- Handle DISM mount/commit/discard and cleanup deterministically.
- Preserve useful logs and failure evidence while safely removing owned temporary files.
- Never delete a user-supplied ISO or completed output automatically.
- Never format/write a USB device without explicit confirmation if/when USB creation is implemented.
- Preserve existing project data and working behavior; do not rewrite unrelated modules.
- Keep user-facing text localized in `cs-CZ`, `sk-SK` and `en-US`.
- No commit or push without explicit user authorization. The user performs Git commits and pushes manually.

## 13. Completion standard

A Builder capability is complete only when its real behavior matches this blueprint, its supported/unsupported scope is explicit, failure and cancellation paths are tested, outputs are independently validated, and the user interface reports truthful state. A successful compilation or a planning report alone is not completion.

**NØVA OS Builder prepares the Windows installation. NØVA Welcome configures the installed system and owns the Classic/Modern Desktop Experience choice.**


## Builder runtime status (2027-01-01)

- Servicing pipeline runs via elevated helper (UAC), original ISO preserved.
- Settings persist to %LOCALAPPDATA%\NØVA OS\settings.json (debug toggle).
- Structured logging to %LOCALAPPDATA%\NØVA OS\builder.log with duration_ms.
- Debug overlay toggled via F12 / Ctrl+Shift+D.
- HW check async; DISM read-only with explicit consent; SHA comparison.
- Remaining for retest: dropdown scroll wheel, download progress/cancel/retry/hash/log UI, Home layout 1400x900.
