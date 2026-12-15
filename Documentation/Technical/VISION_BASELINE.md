# NØVA OS — Technical Vision Baseline

> **DOCUMENT CLASS: FROZEN / IMMUTABLE BASELINE**  
> **Baseline ID:** NOVA-VISION-001  
> **Version:** 1.0  
> **Established:** 2026-12-15  
> **Applies to:** NØVA OS product ecosystem and all of its applications  
> **Authority:** Product owner  
> **Status:** FROZEN — changes to this file are not permitted

---

## 0. Immutable status and change-control contract

This document defines the foundational technical and product vision of NØVA OS. It is not a roadmap, implementation specification, status report or marketing page. It describes the enduring identity, purpose, boundaries and non-negotiable engineering principles of the product.

**This baseline must not be edited, rewritten, reformatted in a way that changes its meaning, or silently replaced.**

The following rules apply:

1. The contents of this file are frozen at version 1.0.
2. Implementation work must adapt to this baseline, not silently redefine it.
3. A proposed change to the vision must be documented in a separate proposal. It must state the exact baseline principle affected, the reason, alternatives, consequences and compatibility impact.
4. A proposal becomes an accepted amendment only after explicit approval by the product owner.
5. An accepted amendment is recorded in a new, separate, versioned amendment document. This original file remains unchanged.
6. If an amendment changes the foundational direction, create a new baseline version alongside the old one. Never overwrite the historical baseline.
7. No AI agent, developer, automated refactor, generated documentation task or implementation prompt is authorized to alter this file on its own.
8. When implementation appears to conflict with this baseline, report the conflict. Do not resolve it by changing the baseline.

### Technical enforcement

A statement in Markdown cannot make a Git file cryptographically or administratively immutable. The repository must reinforce this policy through:
- protected branch rules and required review;
- a `CODEOWNERS` rule requiring product-owner review for this file and the amendment directory;
- pull-request checks that flag modifications to this baseline;
- separate amendment records instead of edits to the baseline.

Until those repository controls are configured and verified, the document is **policy-frozen**, not technically write-protected. Do not claim that GitHub currently enforces these controls unless branch protection and CODEOWNERS have been checked.

---

## 1. Product identity

NØVA OS is a Windows-based operating-system experience and supporting application ecosystem. It is built around the idea that a Windows installation should be deliberately configured for the way its owner uses the computer, without forcing the owner to accept unnecessary consumer clutter or opaque system changes.

NØVA OS is not a replacement Windows kernel, a separately developed operating-system kernel, or an independent Windows-compatible implementation. It builds on genuine Microsoft Windows installation media and uses supported Windows deployment and servicing mechanisms to prepare a customized installation experience.

The product consists of three cooperating application surfaces:

- **NØVA OS Builder** — prepares and produces the customized Windows installation media.
- **NØVA OS Welcome** — provides the first-run and initial setup experience after installation.
- **NØVA OS Control Center** — provides ongoing configuration, visibility and control after setup.

The applications are parts of one product experience. They must share a coherent identity, consistent configuration concepts and explicit integration contracts.

**Product tagline:** “Your setup. Your experience.”

## 2. Purpose

NØVA OS exists to give the owner a clear, controlled and understandable Windows setup.

The product aims to:

- provide a clean and intentional Windows installation experience;
- reduce unnecessary preinstalled consumer clutter and avoidable background overhead;
- offer meaningful configuration profiles for different usage patterns;
- make system changes visible and understandable;
- keep the owner in control of configuration choices;
- preserve essential Windows security, update, recovery and servicing capabilities;
- provide a consistent journey from image creation through first boot to ongoing system management.

The product must prefer transparent, maintainable and testable system configuration over hidden tricks, unexplained modifications or short-lived performance folklore.

## 3. Product boundaries

### 3.1 Built on genuine Windows

NØVA OS uses genuine Windows installation media and supported Microsoft deployment technologies. It does not claim to be a Microsoft product or an independently developed operating system.

The product must not bypass Windows licensing, activation, entitlement or other legal requirements. It must not misrepresent the origin of the underlying Windows installation media.

### 3.2 Image preparation, not destructive source modification

The Builder prepares a new installation artifact from a source image. It must never destructively modify the user's original local ISO, WIM or ESD.

All servicing and media modifications must operate on isolated, application-owned working copies. The original source remains identifiable and recoverable for the lifetime defined by the project.

### 3.3 Three-stage product experience

The product experience is continuous:

1. **Build:** prepare and validate the installation image.
2. **Welcome:** guide the owner through the initial experience after installation.
3. **Control:** provide ongoing visibility and intentional configuration after setup.

No application should claim that another application's work succeeded merely because an artifact was copied or a command was started. Integration must be verified at the actual boundary.

## 4. Configuration philosophy

NØVA OS is intended to support distinct usage profiles rather than one opaque universal preset.

The established profile concepts are:

- **Gaming**
- **Gaming & Streaming**
- **Everyday**

Profiles are starting points for configuration. They must not be treated as permission to apply undocumented, irreversible or unsafe changes.

The owner must be able to understand what a setting changes and why it belongs to a profile. Where a setting is reversible, its reversal behavior must be defined and tested. Where a setting is not reversible or has material risk, that fact must be disclosed before application.

A profile must not silently override an explicit owner choice without a clearly defined rule and visible indication.

## 5. Non-negotiable system integrity principles

The following components and capabilities are protected product invariants:

- Windows Defender and its core protection capabilities;
- Windows Firewall;
- Windows Update and Windows servicing;
- Windows Recovery and recovery functionality;
- essential boot, installation and system integrity mechanisms;
- required drivers and platform functionality needed for a stable, maintainable installation.

No performance profile may casually remove or disable these capabilities.

Performance optimization is not a justification for compromising security, updateability, recoverability or basic system reliability.

NØVA OS must not use undocumented registry tricks or unsupported service manipulation as a substitute for understanding the actual Windows feature being changed.

## 6. Privacy and unnecessary system overhead

NØVA OS seeks to reduce unnecessary consumer applications, background activity and avoidable data collection where this can be done safely and transparently.

This does not mean indiscriminately disabling every diagnostic, networking, update or background service. Changes must be classified by purpose, impact, security implications and reversibility.

Privacy-related configuration must be described accurately. NØVA OS must not promise “zero telemetry”, “complete privacy” or equivalent absolute claims unless such claims can be technically defined and independently substantiated.

The product must distinguish:
- removal of optional consumer applications;
- disabling optional user-facing features;
- configuring privacy settings;
- changing diagnostic-data behavior;
- disabling essential Windows infrastructure.

These are not interchangeable operations.

## 7. Source, edition and installation-media policy

The current product target is **standard Windows 11 Pro**.

The intended generated installation image must contain only the standard Windows 11 Pro edition. Windows 11 Home, Windows 11 Pro N and other editions are outside the current target.

Edition selection must be based on image metadata, never on an assumed WIM/ESD index. The resulting image must be checked to confirm that it contains the intended edition.

The original Microsoft source media must remain unchanged. A Pro-only working image is produced separately and used for servicing and final ISO creation.

The product must distinguish between:
- source identification;
- file hashing;
- source authenticity verification;
- image edition validation;
- generated artifact validation.

A locally calculated SHA-256 hash is a content fingerprint. It is not, by itself, proof that a file originated from Microsoft or is authentic.

## 8. Owner control and transparency

The owner remains the decision-maker.

The product must:
- explain material configuration choices in understandable language;
- show meaningful operation status and errors;
- avoid fabricated progress, fake activity or misleading success indicators;
- make destructive or high-impact operations explicit;
- avoid overwriting user-owned files without explicit authorization;
- provide enough diagnostic information to understand a failed operation;
- distinguish a completed action from a verified outcome.

A process exit code, copied package, generated file or calculated hash is evidence for a specific step; none alone proves the entire installation experience is correct.

## 9. Reliability and engineering principles

The product must be engineered for repeatable and recoverable operation.

Foundational principles:

1. Long-running operations must not freeze the user interface.
2. External processes must have explicit lifecycle ownership.
3. Errors and non-zero exit codes must not be silently ignored.
4. Cancellation must leave resources in a known and safe state.
5. Mounted images and temporary resources must be tracked and recoverable.
6. Workspace cleanup must verify ownership and must never delete arbitrary user data.
7. Important project state must be persisted deliberately.
8. Generated installation media must be validated before it is reported as complete.
9. Changes to system configuration must be testable and documented.
10. The product must not claim runtime compatibility based only on a successful compile.

Reliability and maintainability take precedence over fragile shortcuts that produce a superficially faster build.

## 10. Visual and interaction identity

The established NØVA OS visual identity is:

- Graphite Black;
- Deep Cosmic Purple;
- Violet Accent;
- Silver;
- a Windows 11-inspired dark visual language;
- Mica-inspired surfaces where supported;
- Exo 2 typography;
- the product tagline “Your setup. Your experience.”

The interface should feel coherent across Builder, Welcome and Control Center. Visual consistency must not come at the cost of accessibility, legibility, localization or clear interaction feedback.

The product's primary language set is Czech, Slovak and English, with automatic initial language selection and an English fallback.

## 11. What this vision does not prescribe

This baseline intentionally does not freeze:
- class names, namespaces or folder structure;
- specific .NET or Windows App SDK versions;
- exact UI layouts, animations or control implementations;
- service interfaces or database/file formats;
- a release schedule or milestone order;
- individual optimization values or registry entries;
- implementation details that may evolve without changing product purpose or invariants.

Those belong in architecture specifications, ADRs, implementation documentation and the roadmap.

## 12. Conflict-resolution rule

When a proposed implementation conflicts with this baseline:

1. Stop before merging the conflicting change.
2. Identify the exact principle and implementation behavior in conflict.
3. Explain the technical and product consequences.
4. Propose a compliant implementation.
5. If the conflict is intentional and cannot be resolved technically, submit a separate vision amendment for explicit product-owner approval.
6. Do not silently reinterpret or edit this baseline to make the implementation appear compliant.

## 13. Baseline declaration

This document is the frozen technical vision baseline for NØVA OS, version 1.0.

It is intended to remain stable while code, architecture, tooling and implementation details evolve around it.

**The implementation may change. The baseline does not.**

Any future change to the foundational vision must be explicit, separately documented, versioned and approved by the product owner.
