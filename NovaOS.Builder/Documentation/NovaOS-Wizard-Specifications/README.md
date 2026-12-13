# Nova OS – Wizard Specification Pack

This package defines the end-to-end Nova OS Build Wizard: Windows source selection, ISO inspection and persistence, official download resolution, downloading, configuration, ISO build, completion and end-to-end validation.

## Purpose
A specification baseline for WIZ-00 through WIZ-09. It is documentation-only and does not modify application source code. Existing code must be audited and preserved where correct; this pack is not a claim that every feature is missing.

## Relationship to Builder documentation
- Authoritative Builder project status: `Documentation/Builder/PROJECT_STATUS.md` (repository root).
- This pack's `Documentation/Development/PROJECT_STATUS.md` is a Wizard-specific phase register only. It tracks WIZ-00..WIZ-09 and references the authoritative Builder status. It never duplicates general project status.
- Architecture standards here complement `Documentation/Builder/PROJECT_ARCHITECTURE.md`.

## Path resolution
The pack is intentionally kept nested at:
`NovaOS.Builder/Documentation/NovaOS-Wizard-Specifications/`
All internal relative links are resolved from the pack root (this directory). Links in `GENERAL-PROMPT.md` use pack-relative paths (`Documentation/Development/...`).

## How to execute a WIZ phase
1. Read `GENERAL-PROMPT.md`.
2. Read `Documentation/Development/AI-Agent-Protocol.md`.
3. Read `Documentation/Development/PROJECT_STATUS.md` (Wizard phase register).
4. Read the relevant standards under `Documentation/Development/Standards/`.
5. Read the selected spec under `Documentation/Development/Implementation/` (e.g. `WIZ-04-...`).
6. Inspect the actual repository before deciding what is missing.
7. Implement, test, review, then stop at READY FOR REVIEW. Only the user marks APPROVED.

## General Prompt
Start Claude Code with `GENERAL-PROMPT.md` and specify the phase (e.g. `WIZ-04`).

Protected path: `NovaOS.Builder/Documentation/Vision/` — do not read, edit, move, rename or delete it. No commits or pushes without explicit approval. Preserve all existing uncommitted changes.