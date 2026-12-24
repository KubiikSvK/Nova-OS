# NØVA DEVELOPMENT AUTOPILOT — COMPLETE PRODUCT IMPLEMENTATION DIRECTIVE

**MISSION: BUILD THE COMPLETE WORKING PRODUCT. DO NOT RETURN TO PLANNING-ONLY MODE.**

Build NØVA Development Autopilot: a persistent Windows development-orchestration platform with a complete Web Control Panel. Its first managed project is NØVA OS Builder.

The goal is a working application that accepts development tasks, coordinates Codex and Claude Code, manages isolated Git workspaces, runs builds and tests, independently reviews changes, recovers interrupted work, and exposes the process through a web interface. This is the authoritative implementation directive. Actual code, tests, and verified runtime behavior remain the source of truth for implementation claims.

## 1. Repository and safety rules

- Never implement directly on `main`.
- Previously approved target branch: `worktree-enable-windows-targeting`.
- A recent run reported creating `C:\\Users\\jvane\\Projekty\\NOVA-OS-Autopilot` on `autopilot/foundation-host`. Reconcile these references before continuing; do not silently assume one supersedes the other.
- Inspect actual Git references, worktrees, repository status, and uncommitted changes before modifying files.
- Preserve tracked, untracked, ignored, and uncommitted user data.
- Never use `git clean`, `reset`, `checkout`, `restore`, `revert`, or `stash` as shortcuts. Never use `git add -A`.
- No commit, merge, push, release, or publication without explicit user authorization.
- Use isolated Git workspaces for individual tasks. Never delete a worktree unless ownership and contents are verified.
- If a safe approved workspace cannot be established, stop before modifying files and report the exact blocker.

Protected areas: `NOVA-VISION-001`, frozen NØVA OS vision and protected documentation, host Windows configuration/security, Defender, Firewall, UAC, and automatic ISO publication/releases. Autopilot must not redefine NØVA OS product vision.

Product independence:
- NØVA Platform must not depend on NØVA OS or Autopilot.
- NØVA OS Builder must remain independently buildable and must not depend on Autopilot.
- Autopilot may manage Builder.
- Platform contains reusable infrastructure, not product-specific logic.
- Storage and orchestration persistence remain Autopilot-owned.
- Avoid speculative abstractions without a real consumer.

## 2. Product architecture

### Autopilot Engine
A persistent Windows background process under the normal user account. Starts at user login using Task Scheduler/user-logon integration. Continues when the browser closes. Owns task state, orchestration, persistence, agent processes, workspaces, recovery, API, and SignalR. Supports graceful startup/shutdown and restart recovery. Do not introduce a Windows Service without a demonstrated requirement.

### Backend
ASP.NET Core Web API plus SignalR. The backend is the source of truth. Required APIs: task create/read/update/cancel/list; project/profile management; agent configuration/status; approvals; execution history; workspace management; build/test results; evidence/artifacts; recovery; health/diagnostics.

### Web Control Panel — mandatory core product
Build a complete responsive web application. All controls must use real backend operations; no mock statistics or inert buttons. NØVA visual identity: dark Graphite Black, Deep Cosmic Purple, Violet Accent, Silver.

Required sections:
1. Dashboard: engine health, active task, queue, completed/failed/escalated counts, agent activity, recent executions, build/test status, project overview.
2. Task Center: create tasks, select project, inspect analysis/proposal/dependencies/conflicts, track lifecycle, pause/cancel eligible tasks, view history, changed files, artifacts.
3. Agent Monitor: Codex/Claude status, role, active task, process state, timestamps, exit codes, available usage data, stdout/stderr, errors.
4. Live Execution Console: live task/agent/build/test/review/repair events; severity distinctions; persistent history after refresh/reconnect.
5. Approval Center: pending operations, risk/reason, affected files/projects, approve/reject, audit history.
6. Git Workspace Manager: worktrees, branches, paths, ownership, Git status, changed files, diff inspection, recovery.
7. Build & Test Center: history, pass/fail/counts, warnings/errors, duration, logs, artifacts, independent review.
8. Project Manager: registered projects, roots, profiles, solution/build/test commands, agent policies, protected paths, docs, health.
9. Recovery Center: interrupted tasks, incomplete runs, uncertain process termination, workspace inconsistencies, safe recovery actions.
10. Settings: engine, agent paths/config, execution/retry limits, profiles, logging, authentication, network binding, retention.

Choose a maintainable web technology compatible with the .NET architecture. Document the choice briefly. Provide loading, empty, error, and disconnected states. Closing the browser must not stop the engine.

## 3. Agent orchestration

**Codex CLI — orchestrator/reviewer:** analyze tasks and docs, identify dependencies and protected decisions, prepare proposals, determine approval needs and sequence, independently review actual diffs and validation evidence, decide repairs, produce evidence-based final assessments.

**Claude Code CLI — implementation agent:** implement approved tasks only in assigned workspaces, follow architecture, run tests, report actual changes and evidence. It cannot change Autopilot policies or approve its own work.

Rules:
- At most one active agent process; sequential execution.
- Maximum two automated repair cycles, then `Escalated`.
- Persist output, exit codes, execution metadata, and artifacts.
- Support cancellation, timeouts, abnormal termination, and process-tree termination.
- Use explicit executable paths and argument lists; avoid unsafe shell-string construction.
- Redact secrets; do not unnecessarily persist credentials.

## 4. Task lifecycle

Implement a persistent transactional state machine with states:
`Draft`, `Analyzing`, `Proposed`, `AwaitingApproval`, `Queued`, `PreparingWorkspace`, `Running`, `Validating`, `Reviewing`, `Repairing`, `Completed`, `Failed`, `Escalated`, `Cancelled`, `NeedsRecovery`.

Reject invalid transitions. Record every transition as an append-only event.

Pipeline:
1. Persist incoming task.
2. Analyze requirements and relevant documentation.
3. Identify dependencies, affected components, protected decisions, and conflicts.
4. Produce execution proposal.
5. Apply approval policy.
6. Create isolated workspace.
7. Claude implements.
8. Collect evidence.
9. Run build and tests.
10. Codex independently reviews actual changes and evidence.
11. Run bounded repair if necessary.
12. Complete or escalate.
13. Persist final report and artifacts.

The engine must be restart-safe.

## 5. Autonomy and approval policy

Ordinary bounded development within a registered project workspace may proceed autonomously: reading, analysis, editing source, adding tests, configured builds/tests, local Git inspection, task worktree creation, bounded repairs, and reports.

Explicit approval is required for:
- Frozen architecture/product vision changes.
- Protected host/security configuration changes.
- Destructive operations.
- Deletion of uncertain/user-owned workspaces.
- Commit, merge, push, release, or publication.
- Agent policy changes.
- Access to secrets outside approved configuration.
- Operations outside registered project boundaries.

Do not request manual approval for every routine low-risk operation. Persist and audit decisions.

## 6. Git workspace manager

Each task gets a dedicated branch/worktree, e.g. `autopilot/task-<id>-<slug>`. Persist path, branch, and ownership metadata. Collect Git status and diffs. Preserve original working directory and all user changes. Never overwrite user changes or delete uncertain workspaces. No automatic commit, merge, or push. A Git worktree is change isolation, not an OS security sandbox.

## 7. Build, test, and review

For each task:
- Detect configured solution/project.
- Run configured build and tests.
- Capture complete logs, exit codes, counts, and duration.
- Collect changed-file inventory and diff.
- Have Codex independently review actual changes and evidence.
- Evaluate acceptance criteria.
- Repair at most twice, then escalate.
- Persist results.

A successful process exit code alone is insufficient. Never mark unexecuted tests as passed or placeholder tests as meaningful validation. Mark `Completed` only when acceptance criteria are met.

## 8. Persistence and recovery

Use SQLite as initial source of truth. Persist projects/profiles, tasks/attempts, agent runs, append-only events, approvals, workspaces, build/test/review results, evidence/artifact references, recovery records, and configuration. Use migrations and transactional state transitions.

Implement startup recovery and detection of interrupted tasks, incomplete agent runs, and inconsistent workspaces. Never silently resume uncertain operations.

## 9. Security

- Authentication and authorization.
- Local/private-network binding by default; no public admin API.
- Secret redaction.
- Explicit project-root boundaries and protected paths.
- Validated executable paths.
- Async stdout/stderr draining.
- Timeouts, cancellation, process-tree termination, Windows Job Objects where appropriate.
- Crash handling, input validation, path traversal protection.
- Do not modify Defender, Firewall, UAC, or host security policy.
- Do not claim OS-level sandboxing from same-user execution or Git worktrees.

## 10. NØVA OS Builder integration

After the Autopilot foundation and orchestration work, register NØVA OS Builder as the first managed project. Do not rewrite it.

Preserve its .NET 10 WinUI 3 architecture; Builder, Control Center, Welcome, Shared.Contracts; Fido ISO download; authenticity verification; image inspection; localization; tests; branding and protected product vision.

Create a project profile with repository root, solution, build/test commands, documentation, protected paths, allowed operations, and validation requirements. First verify Builder independently builds/tests; then execute a real controlled task through Autopilot. Do not publish an ISO or release.

## 11. Implementation milestones

These define delivery order, not permission to stop after planning.

1. **Repository/foundation:** verify approved branch/workspace; reconcile `autopilot/foundation-host` with `worktree-enable-windows-targeting`; preserve data; verify Platform/Storage; build and run real tests.
2. **Persistent host:** Windows background host, ASP.NET Core API, lifecycle, SQLite/migrations, structured logging, health, task persistence, restart recovery, tests.
3. **Orchestration:** state machine, queue, analysis/proposals, approvals, events, history, recovery.
4. **Agent integration:** safe process runner, Claude/Codex CLI, structured responses, streaming, cancellation, timeouts, process-tree handling.
5. **Git manager:** per-task worktrees, ownership, recovery, diff/status, safe lifecycle.
6. **Build/test/review:** validation engine, evidence, independent Codex review, repair cycles, completion/escalation.
7. **Web Control Panel:** all ten sections above, real backend operations, SignalR, refresh/reconnect/restart tests.
8. **Builder integration:** project profile, build/test configuration, protected paths, controlled real task.
9. **End-to-end delivery:** demonstrate engine startup, web connection, task submission, Codex proposal, workspace creation, Claude implementation, build/tests, independent review, a deliberately tested repair cycle, persisted results, browser reconnect, engine restart/recovery, and correct terminal task state.

Do not claim end-to-end success unless actually executed.

## 12. Engineering quality

Production-quality C#, DI, separation of concerns, structured logging, consistent errors, CancellationToken propagation, async I/O, meaningful unit/integration/end-to-end tests. No fake implementations, inert UI controls, speculative abstractions, swallowed exceptions, hardcoded secrets, or unsupported security claims.

## 13. Working protocol

For each milestone: inspect actual code, implement the smallest complete functional increment, build, test, inspect diffs, verify acceptance criteria, persist evidence, and continue.

Do not stop at scaffolding if a working vertical slice is possible. Do not endlessly retry failing tools. Diagnose, use a safe supported alternative, or report a concrete blocker. Avoid repeated documentation reviews and recap documents. Make conservative non-blocking decisions and document briefly.

## 14. Definition of Done

Complete only when:
- Background engine runs independently.
- Secured API works.
- Persistence and recovery work.
- Tasks can be created, queued, executed, reviewed, and completed.
- Claude and Codex are genuinely integrated.
- Git workspaces are safely managed.
- Build/test validation is automated.
- Independent review and bounded repairs work.
- Complete Web Control Panel is operational.
- Live events/logs, approvals, and audit history work.
- Builder is registered as first managed project.
- A real end-to-end development task succeeds.
- Meaningful automated tests and setup/operation docs exist.

A compiling collection of projects, mock dashboard, CLI launch test, or CRUD database alone does not meet Definition of Done.

## 15. Immediate action

Reconcile the current repository/worktree with approved target `worktree-enable-windows-targeting`. Verify the reported `autopilot/foundation-host` worktree and copied source using actual filesystem and Git metadata. Preserve both original and copied data until their relationship is clear.

Then implement all milestones. Do not return with another architecture proposal. Do not stop after the host, API, or decorative dashboard. Continue until Definition of Done, unless a genuine protected-boundary blocker requires user intervention.

After each milestone report only factual evidence: what works, changed files, build/test commands and results, remaining defects, current milestone, next action. Distinguish verified from planned functionality.

**FINAL OBJECTIVE: A working NØVA Development Autopilot with a complete Web Control Panel, capable of autonomously developing and validating NØVA OS Builder under the user's safety and approval policies. BUILD THE PRODUCT. NOT ANOTHER PLAN.**
