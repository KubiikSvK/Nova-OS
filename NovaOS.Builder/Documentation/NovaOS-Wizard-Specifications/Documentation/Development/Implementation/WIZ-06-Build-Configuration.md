# WIZ-06 – Profile-Neutral Build Configuration and Universal Baseline

Status: SPECIFICATION UPDATED — IMPLEMENTATION AUDIT REQUIRED.

## Product decision

The Wizard must not contain a usage-profile selection step. Do not ask the user to choose Gaming, Gaming & Streaming, Everyday or Custom Profile before building the ISO.

Builder produces one universal, profile-neutral Windows 11 Pro ISO. Every build uses the same approved, hardware-independent offline baseline.

## Wizard behavior

Target Wizard flow:
1. Windows Source — select/download source, inspect it and persist source metadata.
2. Build ISO — choose/confirm output destination, review the universal baseline summary and run the ISO build.
3. Completion — show verified output details and next steps.

There is no separate System Configuration / profile-selection step. Do not replace it with another profile picker under a different name. The Build ISO step may show a read-only summary of the universal baseline; it must not expose profile-specific choices.

## Responsibility boundary

- Builder / offline ISO: approved universal baseline only (for example approved consumer-component/provisioning removal, privacy defaults and validated service/task defaults).
- Welcome: first-run hardware detection and initial post-install configuration; may apply an initial runtime usage profile after installation.
- Control Center: ongoing Gaming, Streaming and Everyday runtime profiles, hardware-aware tuning, user overrides and rollback.
- Profile manifests may be packaged as runtime data for Welcome/Control Center, but must not branch Builder's ISO output.

Do not apply CPU scheduling, power management, GPU, RAM, network or other hardware-/usage-dependent performance tweaks during offline ISO servicing.

## Existing-code migration note

The current repository has a Build Configuration page/ViewModel, persisted NovaProfile configuration and a profile marker in the build pipeline. These are legacy implementation details that conflict with this target. Audit their usages and dependencies before removal or migration. Do not silently leave a profile choice affecting ISO output.

This specification update is documentation-only. It does not authorize application-code changes.

## Acceptance criteria

- [ ] Wizard has no profile-selection step or profile selector.
- [ ] Target Wizard navigation is Windows Source → Build ISO → Completion.
- [ ] Build ISO screen exposes output settings and a read-only universal-baseline summary only.
- [ ] Same approved offline baseline is applied regardless of intended usage.
- [ ] No profile marker or profile-specific offline tweak is written into the image.
- [ ] Hardware-/usage-dependent performance settings are deferred to Welcome/Control Center.
- [ ] Existing profile UI/model/marker dependencies are audited and safely retired/migrated in a separately authorized implementation.
- [ ] Project state and build manifest record the baseline/catalog version, not a usage-profile selection.
- [ ] Tests verify the absence of profile-dependent build branching and validate baseline selection/persistence.
