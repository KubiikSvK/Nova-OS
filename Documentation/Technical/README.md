# NØVA OS — Technical Documentation

> **Status:** living engineering documentation  
> **Repository:** `KubiikSvK/Nova-OS`  
> **Baseline branch audited:** `worktree-enable-windows-targeting`  
> **Baseline commit:** `c57fe0902edd70766af7f6f62f93e72589e240b4`  
> **Last audited:** 2026-12-15

This directory is the central engineering reference for the NØVA OS solution. It describes the implementation visible in the audited branch and explicitly separates implemented behavior from intended architecture and future work.

## Start here

- [Frozen Technical Vision Baseline](VISION_BASELINE.md) — immutable product principles and engineering invariants (version 1.0)

| Document | Purpose |
|---|---|
| [Architecture](ARCHITECTURE.md) | Solution topology, application boundaries, runtime composition and navigation |
| [Applications](APPLICATIONS.md) | Responsibilities and current implementation state of Builder, Welcome and Control Center |
| [Builder pipeline](BUILDER_PIPELINE.md) | Windows source acquisition, inspection, configuration and ISO generation |
| [Data and persistence](DATA_AND_PERSISTENCE.md) | Project model, JSON storage, configuration and state ownership |
| [Security and trust](SECURITY_AND_TRUST.md) | Trust boundaries, process execution, file safety, integrity and known risks |
| [Testing and quality](TESTING_AND_QUALITY.md) | Test topology, CI, verification evidence and quality gates |
| [Known gaps and roadmap](KNOWN_GAPS_AND_ROADMAP.md) | Verified limitations, risks and recommended implementation order |
| [Architecture decisions](ARCHITECTURE_DECISIONS.md) | Accepted product constraints and architecture decisions |

## Documentation rules

1. **Code is the source of truth for implementation status.** A design document or roadmap entry does not prove that a feature exists.
2. **Implemented does not mean runtime-verified.** Windows mounting, DISM servicing, UAC, MSIX provisioning and bootability require runtime tests on supported Windows environments.
3. **Approved does not mean implemented.** Product decisions are recorded separately from code status.
4. **Never infer authenticity from a checksum alone.** SHA-256 identifies content; authenticity requires a trusted reference or signature.
5. **Do not modify user source media.** Build operations must use isolated working copies.
6. **Keep the original ISO and local source files untouched.**
7. **Preserve protected Windows components:** Defender, Firewall, Windows Update/servicing and Recovery.
8. Update this documentation in the same change when architecture, contracts, lifecycle, build behavior or security boundaries change.

## Status vocabulary

- **Implemented:** behavior exists in the audited source.
- **Partially implemented:** some pieces exist, but the end-to-end behavior is incomplete.
- **Implemented — not runtime-verified:** code and/or tests exist, but required Windows runtime validation has not been demonstrated.
- **Planned / accepted:** a product or architecture decision exists, but implementation is not present.
- **Not implemented:** no supporting implementation was found in the audited scope.
- **Needs verification:** evidence is insufficient or conflicting.

## Scope and limitations

The baseline is a source review of the named branch and commit, not a fresh Windows runtime execution. Existing application-specific documentation, Wizard specification files, historical audits and vision documents remain in their current locations. This directory consolidates the technical view; it does not replace those source documents.

For Builder Wizard phase tracking, see `NovaOS.Builder/Documentation/NovaOS-Wizard-Specifications/Documentation/Development/PROJECT_STATUS.md`. For the repository's existing project status and historical audit records, see `Documentation/Builder/` and `Documentation/ENGINEERING_SECURITY_AUDIT.md`.
