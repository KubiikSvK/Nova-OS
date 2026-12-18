# Architecture and Product Decisions

This register records decisions that constrain implementation. A decision is not evidence that the feature is already implemented.

## ADR-001 — Supported Windows edition

**Status:** Accepted product requirement  
**Decision:** The generated installation image targets standard Windows 11 Pro only. Windows 11 Home, Pro N and other editions are excluded.  
**Implementation state:** Not complete. The current build code consumes a selected image index and defaults to index 1.  
**Required implementation:** Identify the intended edition from WIM/ESD metadata, validate exact edition identity, export it to a separate working WIM and verify the resulting image before servicing.

## ADR-002 — Preserve original source media

**Status:** Accepted  
**Decision:** The original local ISO/WIM/ESD is immutable. Downloaded source media is retained as a source artifact while the project is active. All destructive operations run against a working copy.  
**Implementation state:** The current build copies ISO contents to a temporary work directory before modification. A stable source/workspace lifecycle is not yet implemented.  
**Required implementation:** Workspace ownership metadata, source hash, copy verification and safe cleanup.

## ADR-003 — Stable project workspace

**Status:** Accepted architecture direction  
**Decision:** Use a stable workspace keyed by ProjectId, rather than a new untracked temporary directory for each build.  
**Proposed root:** `%TEMP%/NovaOS/Projects/{ProjectId}/`  
**Proposed layout:** `Source/`, `Media/`, `Mount/`, `Logs/`, `workspace.json`.  
**Output:** Final ISO remains outside the workspace at a user-selected destination.  
**Implementation state:** Not implemented. Current build uses `NovaOS_Build_{GUID}` and deletes it in `finally`.  
**Open detail:** Final cleanup/retention policy must preserve the ability to inspect failures and repeat builds while still preventing indefinite disk growth.

## ADR-004 — Automatic destination for Fido downloads

**Status:** Accepted  
**Decision:** Fido-downloaded ISO files go automatically into the project's source workspace. The user should not need to choose a destination folder or filename.  
**Implementation state:** Not implemented in the Wizard flow. Current source step requires `DestinationDirectory` and `DestinationFileName`.  
**Constraint:** Do not change the generic download service's path safety guarantees when introducing workspace-owned destinations.

## ADR-005 — Separate source media from servicing image

**Status:** Accepted  
**Decision:** Mount the source ISO read-only for file access, copy media to the workspace, export the standard Pro image to a new working WIM, mount that working WIM and apply changes there. Rebuild the bootable ISO from the working media copy.  
**Implementation state:** Partially implemented. Current code copies media and mounts the selected WIM/ESD index, but does not implement the complete Pro-only export workflow.  
**Constraint:** DISM services WIM/ESD images; it does not directly edit an ISO file.

## ADR-006 — Async build operations and progress

**Status:** Accepted  
**Decision:** Long-running operations must not freeze the UI. DISM, media copy, downloads and ISO creation should be asynchronous, cancellable where safe and report useful progress/logs.  
**Implementation state:** Download and inspection paths are asynchronous. Build orchestration awaits external processes, but the current build has coarse progress, no complete cancellation path and no live DISM output stream.  
**Required implementation:** Shared process runner and operation lifecycle abstraction.

## ADR-007 — Protected Windows components

**Status:** Accepted  
**Decision:** Windows Defender, Windows Firewall, Windows Update/servicing and Windows Recovery remain protected and are not removed/disabled by profiles.  
**Implementation state:** The tweak catalog marks these components protected. Runtime image validation remains required.

## ADR-008 — Integrity terminology

**Status:** Accepted engineering rule  
**Decision:** SHA-256 is described as a content fingerprint or integrity comparison, not as proof of authenticity.  
**Implementation state:** Source and output hashing exist. Trusted Microsoft reference validation is not demonstrated in the current workflow.

## ADR-009 — Explicit approval and implementation status

**Status:** Accepted workflow rule  
**Decision:** Specification phases may be implemented but are not considered user-approved until the user explicitly approves them. Audits should be read-only unless implementation is explicitly requested.  
**Implementation state:** The Wizard phase register documents this distinction. Preserve it in future technical updates.


## ADR-010 — Universal profile-neutral ISO and runtime usage profiles

**Status:** Accepted product and architecture decision  
**Decision:** Builder creates one universal, profile-neutral Windows 11 Pro ISO. The Wizard must not ask users to select Gaming, Streaming, Everyday or Custom Profile before compilation. ISO-based tweaks are limited to the approved hardware-independent baseline.  
**Ownership:** Welcome performs first-run hardware detection and initial post-install configuration. Control Center owns ongoing usage profiles (Gaming, Streaming, Everyday), hardware-aware tuning, user overrides and rollback. Profile manifests may be distributed as data for runtime components, but must not branch offline ISO output.  
**Explicit exclusions from offline ISO profile logic:** CPU scheduling, power management, GPU tuning, RAM tuning, network tuning and other hardware-/usage-dependent performance tweaks.  
**Wizard target flow:** Windows Source → Build ISO → Completion. The Build ISO stage may collect output destination and show a summary, but it does not contain a usage-profile selector.  
**Implementation state:** Documentation decision accepted; existing profile-selection UI/configuration model and profile marker are still present in the audited code and are now legacy behavior to be removed/refactored in a separately authorized implementation task. No application code is changed by this decision record.
