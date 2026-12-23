# NØVA OS — Documentation System

**Status:** revised documentation baseline, derived from the supplied `Documentation.zip` and project context available on 2026-12-18.  
**Authority:** this directory is the canonical, governed reference for the NØVA ecosystem.  
**AI write policy:** read-only. AI agents may read and cite this directory but must not create, edit, rename, move, or delete files here. All AI-authored working material belongs in `WORK/`.

## Start here

1. `00_VISION/` — product intent and principles. The original vision files were not included in the supplied archive; this section deliberately marks the gap instead of inventing their contents.
2. `01_ECOSYSTEM/` — products, responsibilities, terminology and ecosystem boundaries.
3. `02_TECHNOLOGY/` — technology inventory and platform-specific notes.
4. `03_ARCHITECTURE/` — architecture rules, dependencies, persistence and data boundaries.
5. `04_PROJECTS/` — project-specific architecture, status, roadmaps, guides and notices.
6. `05_ENGINEERING/` — development workflow and quality standards.
7. `06_SECURITY/` — security principles and the dated source audit.
8. `07_STATUS/` — consolidated status and documentation discrepancies requiring verification.
9. `08_HISTORY/` — historical audits and original documentation index; not current implementation truth.
10. `WORK/` — the only writable documentation workspace for AI-generated and temporary documents.

## Truth labels

- **Implemented** — supported by current code/test evidence. A document derived only from the supplied documentation archive is not enough to prove current implementation.
- **Partial** — some behavior exists; gaps are listed.
- **Planned** — approved or proposed direction, not implemented.
- **Historical** — retained for context; do not treat as current instructions.
- **Unverified** — requires inspection of the current repository/code before reliance.
- **Decision required** — conflicting or ambiguous source statements need owner resolution.

Every status claim must include an evidence date and point to code, tests, CI, or a decision record where possible. Do not silently convert roadmap items into implemented features.

## Read-only governance

The canonical documentation is immutable to AI agents. If an agent discovers a defect, stale statement, missing evidence, or improvement:

1. Do not edit canonical documentation.
2. Create a proposal/report in `WORK/` with exact target path, evidence, proposed change, impact, and date.
3. Wait for the repository owner to approve and apply the change (or explicitly authorize a maintainer workflow).
4. After the canonical docs are updated by an authorized maintainer, archive or close the corresponding WORK item.

`WORK/` is not a second documentation tree. It is a temporary staging area, not an alternative source of truth.

## Scope and limitations

This revision reorganizes and reconciles the supplied documentation archive. It is not a fresh source-code audit. Some source documents contain contradictory or stale statements; those are explicitly called out in `07_STATUS/DOCUMENTATION_REVIEW_FINDINGS.md`. Current code and tests must decide implementation truth.
