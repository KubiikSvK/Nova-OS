# Nova OS – Wizard Phase Register

This is a Wizard-specific phase register. It is NOT the authoritative project status.

Authoritative Builder project status: `Documentation/Builder/PROJECT_STATUS.md` (relative to repository root).
This register tracks WIZ-00 through WIZ-09 only.

## Wizard scope
1. Wizard entry and project selection.
2. Windows source selection.
3. ISO inspection and metadata persistence.
4. Build execution and ISO creation using a universal profile-neutral baseline.
5. Completion, recovery and reopening.

## Phase register
| Phase | Scope | Status | Evidence / notes |
|---|---|---|---|
| WIZ-00 | Architecture and state audit | Audit required | Read-only audit; no implementation changes. |
| WIZ-01 | Windows source selection | Partially implemented historically; verify | Verify against actual code. |
| WIZ-02 | ISO inspection and persistence | Partially implemented historically; verify | Verify against actual code. |
| WIZ-03 | Fido URL resolution | IMPLEMENTED – NOT VERIFIED | FidoProvider shipped (Phase 1.11.1); tests pass. Not user-approved. |
| WIZ-04 | Windows ISO download service | IMPLEMENTED – NOT VERIFIED | WindowsIsoDownloadService shipped (Phase 1.11.2); 6 tests pass. Not user-approved. |
| WIZ-05 | Download UI integration | IMPLEMENTED – NOT VERIFIED | WindowsDownloadViewModel rewritten to orchestrate Fido + IWindowsIsoDownloadService + inspection; ViewModelLocator and page updated; build passes. |
| WIZ-06 | Profile-neutral build configuration and universal baseline | SPECIFICATION UPDATED — IMPLEMENTATION AUDIT REQUIRED | Remove the profile-selection step from the target Wizard flow; audit/retire legacy profile UI, persistence and build marker. Build ISO may show output settings and a read-only universal-baseline summary. |
| WIZ-07 | ISO build pipeline | IMPLEMENTED – NOT VERIFIED | BuildIsoViewModel orchestrates mount/copy/wim/commit/oscdimg/sha256; success only after output verified. |
| WIZ-08 | Completion and recovery | IMPLEMENTED – NOT VERIFIED | WizardCompletionPage reflects actual BuildProjectStatus; back nav/retry via wizard. |
| WIZ-09 | End-to-end validation | IMPLEMENTED – NOT VERIFIED | 15 tests pass; build 0 errors/warnings; runtime checks (UAC/DISM/mount) not run in this environment. |

Statuses: NOT STARTED, IN PROGRESS, IMPLEMENTED – NOT VERIFIED, READY FOR REVIEW, APPROVED, BLOCKED.
Only the user may mark a phase APPROVED. Never mark APPROVED without explicit user approval. Implementation status here is not approval.