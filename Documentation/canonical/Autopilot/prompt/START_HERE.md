# NØVA Development Autopilot — handoff package

## Included files

- `PROMPT.md` — authoritative implementation directive and Definition of Done.
- `IMPLEMENTATION_STATUS.md` — last reported implementation state and next actions.
- `ARCHITECTURE.md` — target architecture and component boundaries.

## Installation

1. Extract this package.
2. Copy the four Markdown files into `NOVA-OS/NOVA-Development-Autopilot/`.
3. If that directory already contains source code, copy only these Markdown files. Do not replace `src/`, `tests/`, or existing project files.
4. Open Claude Code at the repository root.
5. Send:

   `Read NOVA-Development-Autopilot/PROMPT.md completely. Inspect IMPLEMENTATION_STATUS.md and the actual Git/worktree state. Reconcile the approved branch/workspace safely, then resume implementation from the first incomplete milestone. Build, test, verify, and update IMPLEMENTATION_STATUS.md with evidence. Do not return to planning-only mode.`

## Important

The status file reflects the last reported run, not a fresh audit. The reported `autopilot/foundation-host` branch must be reconciled with the previously approved `worktree-enable-windows-targeting` target before implementation continues.

Do not overwrite existing project files or discard user changes while installing this package.
