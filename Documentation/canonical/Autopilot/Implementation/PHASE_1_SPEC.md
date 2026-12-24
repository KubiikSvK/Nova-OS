# NØVA Development Autopilot — Phase 1 Implementation Specification

**Document ID:** NOVA-AUTO-IMPL-001  
**Status:** Ready for implementation planning  
**Version:** 1.0

## 1. Phase 1 objective

Deliver a working Windows MVP that can safely complete one bounded code task against a configured NØVA project:

**discover environment → validate project → create isolated worktree → run Claude → build/test → run Codex review → repair if needed → integrate → verify → record evidence.**

Phase 1 proves the complete control loop. It does not attempt to autonomously finish the entire Builder backlog.

## 2. Preconditions and environment discovery

Before implementation, inspect and report:
- Windows version/build.
- Installed .NET SDKs and runtimes.
- Visual Studio / Build Tools and MSBuild availability.
- Git version and configuration.
- Claude Code executable path and version.
- Codex CLI executable path and version.
- Existing FreeLLMAPI endpoint and reachability at `http://localhost:31415`.
- Existing Claude/Codex configuration references to the gateway, without exposing secrets.
- NØVA OS repository path, remote and branch.
- Existing solution and test commands.
- Available disk space for worktrees/build outputs.

Do not alter any of these settings during discovery.

## 3. Phase 1 deliverables

### D1 — Solution skeleton
- .NET solution.
- WinUI 3 app shell.
- Headless-capable orchestration core.
- Projects separated by responsibility.
- Unit-test projects.
- Architecture and security docs included.

### D2 — Project registration
- Register a project with repository path, canonical remote, target branch, build/test commands and protected paths.
- Validate repository identity and branch.
- Reject `main`.
- Detect dirty source worktree and stop without modifying it.

### D3 — FreeLLMAPI / CLI diagnostics
- Verify gateway TCP/HTTP reachability using only confirmed endpoint behavior.
- Discover CLI paths and versions.
- Inspect existing CLI configuration safely.
- Do not change settings or expose credentials.
- Perform a harmless agent smoke test only after explicit user action in the MVP UI.
- Record gateway health separately from CLI agent health.

### D4 — Agent adapters
- Claude Code adapter.
- Codex CLI adapter.
- Asynchronous process output.
- Cancellation and process-tree termination.
- Timeouts.
- Structured result envelope.
- No invented CLI switches: inspect installed CLI help/docs and use supported machine-readable output where available.

### D5 — Git worktree manager
- Verify source repo and configured base branch.
- Create task branch and worktree under Autopilot-owned workspace root.
- Validate path containment.
- Capture baseline commit.
- Capture diff/status after implementation.
- Prepare integration only into `worktree-enable-windows-targeting`; stop before commit/merge until explicit owner authorization.
- Never touch `main`.
- Preserve failed worktrees.

### D6 — Build/test runner
- Execute only project-configured commands.
- Capture command, working directory, exit code, stdout/stderr and duration.
- Parse test results where available.
- Distinguish skipped/not-run from passed.
- Re-run after repair and after integration.

### D7 — Task state and evidence
- SQLite persistence with migrations.
- Task lifecycle and attempt history.
- Agent run records.
- Build/test/review evidence.
- Recovery on application restart.
- Redacted structured logs.

### D8 — Minimal UI
- Environment health.
- Project selection.
- Task creation/selection.
- Start/pause/cancel.
- Live activity.
- Evidence and final result.
- Escalation display.

## 4. Suggested project layout

```text
NOVA-Development-Autopilot/
├── src/
│   ├── Nova.Autopilot.App/
│   ├── Nova.Autopilot.Core/
│   ├── Nova.Autopilot.Orchestration/
│   ├── Nova.Autopilot.Agents/
│   ├── Nova.Autopilot.Git/
│   ├── Nova.Autopilot.Execution/
│   ├── Nova.Autopilot.Storage/
│   ├── Nova.Platform.Contracts/
│   ├── Nova.Platform.Configuration/
│   ├── Nova.Platform.Diagnostics/
│   ├── Nova.Platform.Security/
│   └── Nova.Platform.Processes/
├── tests/
│   ├── Nova.Autopilot.Core.Tests/
│   ├── Nova.Autopilot.Agents.Tests/
│   ├── Nova.Autopilot.Git.Tests/
│   ├── Nova.Autopilot.Execution.Tests/
│   └── Nova.Autopilot.Integration.Tests/
├── configuration/
└── Documentation/
```

Do not create empty projects just to match this tree. Add each project when its first meaningful implementation is ready.

## 5. First vertical-slice task

Use a deliberately small task in a disposable test repository first. Do not start by editing the real NØVA OS Builder.

The first vertical slice should:
1. Create a temporary local Git repository with a small .NET test project.
2. Register it in Autopilot.
3. Create an isolated task worktree.
4. Ask Claude to implement a small deterministic change and test.
5. Run the configured build/test commands.
6. Ask Codex to review the diff.
7. Simulate a review finding and verify bounded repair behavior.
8. Prepare the integration candidate for the configured development branch; do not commit or merge without explicit owner authorization.
9. Verify the candidate in an isolated validation worktree; record that post-integration validation is pending until authorized integration.
10. Persist all evidence and recover state after an application restart.

After the vertical slice passes, run a second smoke test against NØVA OS with a read-only or documentation-only task. Do not modify Builder implementation without a separately scoped task.

## 6. Acceptance criteria

Phase 1 is complete only when all criteria below pass:

### Environment
- [ ] Detects FreeLLMAPI at the configured localhost endpoint without changing it.
- [ ] Detects Claude Code and Codex CLI paths and versions.
- [ ] Does not reveal or persist API keys.
- [ ] Reports gateway health separately from agent execution health.

### Project and Git safety
- [ ] Rejects `main` as target branch.
- [ ] Rejects an unexpected remote/repository.
- [ ] Refuses to proceed when source worktree has uncommitted changes.
- [ ] Creates a dedicated task branch and worktree.
- [ ] Verifies workspace path containment.
- [ ] Never modifies the user's primary working tree.
- [ ] Never cleans or deletes an unowned worktree.

### Agent lifecycle
- [ ] Runs Claude and Codex as separate processes.
- [ ] Captures stdout/stderr without deadlock.
- [ ] Captures exit code and duration.
- [ ] Supports cancellation and timeout.
- [ ] Terminates process trees on cancellation.
- [ ] Persists normalized agent run records.
- [ ] Handles gateway unavailable/authentication failure safely.

### Verification
- [ ] Runs configured build and tests independently of agent claims.
- [ ] Records exact command profile and result.
- [ ] Does not mark skipped tests as passed.
- [ ] Codex reviews the actual diff and task criteria.
- [ ] Re-runs checks after repair.
- [ ] Re-runs required checks on the integration candidate; actual post-merge checks are performed after separately authorized integration.
- [ ] No unresolved critical/high review finding is accepted.

### Persistence and recovery
- [ ] SQLite migrations work on clean database.
- [ ] Task state survives restart.
- [ ] Interrupted tasks are detected and not blindly resumed.
- [ ] Logs and artifacts are retained according to policy.
- [ ] Secrets are redacted.

### UI and usability
- [ ] UI remains responsive during long operations.
- [ ] User can inspect task, current phase, logs and evidence.
- [ ] User can cancel a running task.
- [ ] Escalated tasks clearly explain why they stopped.

## 7. Implementation order

1. Environment discovery and repository reconnaissance.
2. Architecture decision records and solution skeleton.
3. Core contracts and state machine.
4. SQLite persistence and event model.
5. Safe process runner.
6. CLI adapters and smoke tests.
7. Git/worktree manager.
8. Build/test runner.
9. Orchestration workflow.
10. Minimal WinUI UI.
11. End-to-end disposable-repository tests.
12. NØVA OS read-only/documentation smoke test.
13. Security review and phase report.

## 8. Out of scope

- Full backlog planning for NØVA Builder.
- Automatic pushing to GitHub.
- Pull request creation or release publication.
- Remote agents.
- Parallel editing in the same repository.
- Runtime Windows tuning.
- Host OS DISM servicing.
- Credential changes.
- Automatic changes to the frozen vision.
- Broad refactoring of existing NØVA OS code.

## 9. Definition of done

Phase 1 is done when the vertical-slice acceptance suite passes on the Windows host, the application can recover interrupted tasks, and a complete evidence bundle proves one task from creation through post-integration verification.

A successful compilation alone is not completion.
