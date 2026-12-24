# NØVA Development Autopilot — Architecture

## 1. Product boundaries

NØVA Development Autopilot is a development orchestration product.

- NØVA Platform provides reusable infrastructure.
- Autopilot owns orchestration, task persistence, project profiles, and execution policy.
- NØVA OS Builder is the first managed project and remains independently buildable.
- The Web Control Panel is a client of the backend; it does not own execution state.

```text
NØVA OS Builder ───────┐
                       ├──> NØVA Platform
NØVA Autopilot ────────┘

Web Control Panel ──> Autopilot API ──> Autopilot Engine
                                         ├── SQLite
                                         ├── Git workspace manager
                                         ├── Claude Code CLI
                                         ├── Codex CLI
                                         └── Build/Test/Review engine
```

Platform must not depend on either product. NØVA OS must not depend on Autopilot.

## 2. Runtime topology

### Autopilot Engine
Persistent Windows background process under the normal user account, initially started through Task Scheduler/user logon rather than a Windows Service.

Owns task state, orchestration, SQLite persistence, agent processes, workspaces, recovery, API, and SignalR. Closing the browser must not stop it.

### Backend
ASP.NET Core Web API plus SignalR. Backend is the source of truth. Browser submits commands and receives state/events; it does not run orchestration.

### Web Control Panel
Responsive dark NØVA interface. Required sections: Dashboard, Task Center, Agent Monitor, Live Execution Console, Approval Center, Git Workspace Manager, Build & Test Center, Project Manager, Recovery Center, Settings.

## 3. Agent roles

**Codex CLI:** task analysis/orchestration, proposal generation, independent review of actual changes and validation evidence, repair-cycle decisions.

**Claude Code CLI:** implementation in assigned task workspace, testing, implementation evidence.

Execution is sequential with at most one active agent process and at most two repair cycles before escalation. No agent approves its own work or changes Autopilot policy.

## 4. Task lifecycle

```text
Draft -> Analyzing -> Proposed -> AwaitingApproval (when required)
     -> Queued -> PreparingWorkspace -> Running
     -> Validating -> Reviewing -> Completed

Failure path:
Reviewing/Validating -> Repairing -> Validating -> Reviewing
                                      -> Completed or Escalated

Other terminal/recovery states: Failed, Cancelled, NeedsRecovery
```

Every state transition is persisted as an append-only event. Invalid transitions are rejected.

## 5. Persistence

SQLite is the initial source of truth. Persist projects/profiles, tasks/attempts, agent runs, append-only events, approvals, workspaces, build/test/review results, evidence/artifact references, recovery records, and configuration. Use migrations and transactional transitions.

## 6. Workspace isolation

Each task uses a dedicated Git branch/worktree named like `autopilot/task-<id>-<slug>`. Persist path, branch, and ownership metadata. Collect Git status/diffs. Preserve original working directory and user changes. Never delete uncertain workspaces. No automatic commit/merge/push.

A Git worktree is change isolation, not an OS security sandbox.

## 7. Security

Local/private-network binding by default; authentication/authorization; no public admin API; secret redaction; explicit project roots/protected paths; validated executable paths; asynchronous stdout/stderr draining; cancellation/timeouts/process-tree termination; Windows Job Objects where appropriate. Do not alter Defender, Firewall, UAC, or host security policy. Do not claim OS-level sandboxing from same-user execution or Git worktrees.

## 8. Build, test, review

A task completes only when acceptance criteria are met and evidence is persisted. Run configured build/tests, capture logs/exit codes/counts/duration, collect changed-file inventory/diff, have Codex independently review actual changes/evidence, repair at most twice, then complete or escalate. A successful process exit code alone is insufficient.

## 9. Approval boundaries

Routine bounded development inside registered project workspaces may proceed autonomously. Explicit approval is required for frozen architecture/vision changes, protected host/security configuration, destructive operations, uncertain workspace deletion, commit/merge/push/release/publication, agent policy changes, unapproved secret access, and operations outside registered project boundaries.

## 10. Delivery principle

This describes the target architecture, not proof of implementation. Keep it aligned with actual code and record verified progress in `IMPLEMENTATION_STATUS.md`.
