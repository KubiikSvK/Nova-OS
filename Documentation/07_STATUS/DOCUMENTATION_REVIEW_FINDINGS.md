# Documentation review findings

**Source reviewed:** user-supplied `Documentation.zip` (51,908 bytes), containing 34 Markdown files plus directory entries.  
**Review date:** 2026-12-18.  
**Scope:** documentation content and structure only; no source-code checkout was available in this review.

## Critical inconsistencies to resolve

1. **ISO pipeline contradiction.** Builder status says image inspection and ISO build pipelines are implemented; Known Issues says ISO generation is disabled by safety policy; Welcome says DISM/ISO is intentionally inactive; historical audit says “no ISO engine” and out of scope. The intended product direction also appears to have changed. This must be reconciled against current code and approved product vision.
2. **Welcome source inspection contradiction.** Welcome status says source inspection is a placeholder, while some architecture/status text implies image inspection services or shared source models. Verify exact service implementation and UI wiring.
3. **Builder build pipeline confidence.** Status describes `BuildIsoViewModel` pipeline operations, while other docs describe the functionality as blocked or not runtime-verified. Separate implemented code paths from end-to-end verified user functionality.
4. **Stale roadmap items.** Some roadmap entries list already-documented persistence/configuration capabilities as future work. Reconcile roadmaps with current source and test evidence.
5. **Duplicated AGENTS.md.** Builder, Control Center and Welcome contain identical agent guidance. This creates drift risk. Keep shared rules centrally and project-specific exceptions locally only if required by the repository's actual agent tooling.
6. **Duplicated history audits.** The three `REDESIGN_1.0_PHASE_A_AUDIT_*` documents appear to repeat substantially identical audit material. Preserve all originals; determine whether they are exact duplicates before deduplication.
7. **Vision excluded from archive.** Original README says `NovaOS.Builder/Documentation/Vision/` is protected and left outside the centralized docs. The archive does not contain the vision files. They are required to complete the vision section.
8. **Wizard specification pack excluded.** Original README links to a nested Wizard Specification Pack outside the archive. It must be inventoried and linked without duplicating or silently rewriting its phase register.
9. **Broken relative links likely.** Centralization changes paths; links to `../NovaOS.Builder/Documentation/...` and nested wizard documents will need validation in the real repository.
10. **Audit date and code snapshot.** `ENGINEERING_SECURITY_AUDIT.md` is dated 2026-12-13 and describes a specific solution/test snapshot. It is not proof of the state on 2026-12-18.

## Structural changes made in this revision package

- Grouped documents by subject rather than keeping only one folder per application.
- Retained project-level source documents under `04_PROJECTS/`.
- Moved dated audits and original index into `08_HISTORY/`.
- Added ecosystem, technology, architecture, engineering, security and consolidated status entry points.
- Added a formal AI read-only policy and one writable `WORK/` area.
- Did not invent missing product vision or claim that code has been audited.

## Owner decisions needed

- Supply/approve the original Vision files for integration.
- Decide the canonical statement for ISO/media servicing scope after source verification.
- Confirm whether the Builder, Control Center and Welcome are separate products, app surfaces, or deployment stages.
- Approve the exact canonical root path and whether existing nested documentation packs remain linked or are migrated later.
