# NØVA Development Autopilot — Architecture

**Document ID:** NOVA-AUTO-ARCH-001  
**Status:** Proposed technical architecture  
**Version:** 1.0

## 1. Product definition

NØVA Development Autopilot is a Windows-hosted application that coordinates AI coding agents and deterministic engineering tools to deliver verified software changes.

It is not:
- an LLM chat interface;
- a replacement for Git;
- a build system;
- a privileged Windows administration agent;
- an autonomous product owner;
- a component of the NØVA OS runtime.

It is an orchestration and evidence system. It converts an approved project goal into bounded tasks, runs agents in isolated workspaces, validates their output using real tools, obtains an independent review, and integrates changes only when policy and acceptance criteria are satisfied.

## 2. Goals

1. Run Claude Code and Codex CLI through the user's existing FreeLLMAPI configuration.
2. Work against explicit Git repositories and branches.
3. Isolate each implementation task in a dedicated Git worktree and task branch.
4. Maintain durable task state across application restarts.
5. Execute builds and tests on Windows.
6. Require machine-verifiable evidence rather than trusting agent self-reports.
7. Support autonomous retry and repair with bounded budgets.
8. Keep a complete audit trail of prompts, agent outputs, tool executions, diffs, test results and decisions.
9. Support multiple NØVA projects through project adapters and configuration.
10. Keep the orchestration core independent from the WinUI presentation layer.

## 3. Non-goals for MVP

- Multiple machines or remote worker farms.
- Cloud-hosted orchestration.
- Automatic production deployment or release publication.
- Automatic modification of Windows host security settings.
- Automatic modification of firmware, BIOS or hardware settings.
- Runtime control of end-user Windows installations.
- Automatic rewriting of the frozen NØVA vision.
- Arbitrary agent-to-agent conversation without task and evidence boundaries.
- Unbounded parallel execution.
- A generic visual workflow designer.

## 4. System context

```mermaid
flowchart TB
    User["Product owner / developer"]
    UI["NØVA Autopilot UI"]
    Core["Autopilot Orchestration Core"]
    Store[("SQLite state & audit store")]
    Git["Git / worktree manager"]
    Agents["Agent process adapters"]
    Claude["Claude Code CLI"]
    Codex["Codex CLI"]
    Gateway["FreeLLMAPI localhost:31415"]
    Runner["Windows build & test runner"]
    Repo["NØVA project repository"]
    Artifacts["Logs, diffs, test results, artifacts"]

    User --> UI
    UI --> Core
    Core <--> Store
    Core --> Git
    Git <--> Repo
    Core --> Agents
    Agents --> Claude
    Agents --> Codex
    Claude --> Gateway
    Codex --> Gateway
    Core --> Runner
    Runner --> Artifacts
    Agents --> Artifacts
    Git --> Artifacts
```

FreeLLMAPI is an external model gateway. Claude Code and Codex remain the agent runtimes and own their respective tool-use semantics. Autopilot must not assume that a successful gateway health check proves that an agent can use tools correctly.

## 5. Logical architecture

### 5.1 Presentation

`Nova.Autopilot.App`
- WinUI 3 desktop shell.
- Project selection and connection diagnostics.
- Task queue and task detail.
- Agent activity, logs and tool execution timeline.
- Build/test/review evidence.
- Policy status and escalation queue.
- Start, pause, resume and stop controls.
- No business logic or direct process orchestration in views.

### 5.2 Application orchestration

`Nova.Autopilot.Orchestration`
- Task lifecycle state machine.
- Workflow coordinator.
- Retry and repair policy.
- Agent assignment.
- Review gates.
- Integration coordinator.
- Cancellation and recovery.
- Idempotency and concurrency control.

### 5.3 Core domain

`Nova.Autopilot.Core`
- Task, project, run, attempt, evidence and policy domain models.
- State transitions and invariants.
- Acceptance criteria.
- Result classification.
- No dependency on WinUI, CLI implementation or SQLite.

### 5.4 Agent adapters

`Nova.Autopilot.Agents`
- `IAgentAdapter`.
- `ClaudeCodeAdapter`.
- `CodexCliAdapter`.
- CLI discovery and version inspection.
- Process lifecycle, timeout, cancellation and output capture.
- Normalization of execution results.
- Capability declarations and adapter health.

Agents are launched as child processes using documented CLI options verified against the installed versions. Do not invent flags. At startup, adapters run safe version/help/capability probes and record the discovered CLI version and supported output modes.

### 5.5 Git integration

`Nova.Autopilot.Git`
- Repository discovery and validation.
- Explicit branch/ref validation.
- Dirty-worktree detection.
- Task branch creation.
- Worktree creation and cleanup.
- Diff/stat/status capture.
- Commit creation after all gates pass.
- Integration into the configured target branch.
- Recovery after interrupted operations.

### 5.6 Execution

`Nova.Autopilot.Execution`
- Windows process runner.
- .NET SDK/MSBuild discovery.
- Build and test command profiles.
- Process output capture.
- Exit-code interpretation.
- Test-result parsing.
- DISM capability detection (not enabled for host mutation).
- Optional future VM test adapter.

### 5.7 Persistence

`Nova.Autopilot.Storage`
- SQLite database.
- Versioned migrations.
- Transactional task-state changes.
- Append-only execution event history.
- Artifact metadata and file references.
- Recovery checkpoints.
- No storage of API secrets in SQLite.

### 5.8 Platform integration

`Nova.Platform.*`
- Shared contracts, diagnostics, configuration, security abstractions and process primitives.
- Platform APIs must remain generic and must not reference Builder-specific types.

## 6. Dependency direction

Allowed dependency direction:

```text
App ───────────────┐
                   v
Orchestration -> Core <- Contracts
      |            ^
      v            |
 Agents / Git / Execution / Storage
      |
      v
NØVA Platform abstractions
```

Rules:
- Core must not reference UI, database providers, CLI implementations or project-specific code.
- Adapters implement interfaces defined in Core or Contracts.
- UI communicates through application services / commands, not directly to processes.
- Platform libraries must not depend on Autopilot.
- NØVA OS Builder must not take a dependency on the Development Autopilot.

## 7. Agent operating model

### 7.1 Roles

**Claude Code — primary implementer**
- Implements a bounded task.
- Adds or updates tests.
- Produces a concise implementation report.
- Does not self-approve its work.

**Codex CLI — independent reviewer**
- Reviews the actual diff against task requirements and repository rules.
- Checks correctness, security, regression risk, tests and scope.
- Returns findings with severity, file and line references where possible.
- Must not modify the implementation during review unless explicitly assigned a separate repair task.

Role assignment is configurable. The system must not assume a model is infallible because of its brand or role.

### 7.2 One task, one implementation workspace

Each task receives:
- immutable task ID;
- dedicated branch, e.g. `autopilot/task-<id>-<slug>`;
- dedicated worktree;
- explicit base ref;
- allowed paths;
- forbidden paths;
- acceptance criteria;
- time, retry and token/cost budgets where available.

Do not attach two worktrees to the same local branch. Do not allow two agents to edit the same worktree concurrently in MVP.

### 7.3 Workflow

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Ready: policy and criteria validated
    Ready --> Preparing: create task workspace
    Preparing --> Implementing: workspace ready
    Implementing --> Validating: agent completed
    Implementing --> Failed: fatal process/policy failure
    Validating --> RepairRequired: build/test failed
    Validating --> Reviewing: deterministic checks passed
    RepairRequired --> Implementing: retry budget available
    RepairRequired --> Escalated: retry budget exhausted
    Reviewing --> RepairRequired: actionable findings
    Reviewing --> Integrating: review accepted
    Integrating --> PostIntegrationValidation: candidate prepared
    PostIntegrationValidation --> Completed: candidate verified; awaiting authorized integration
    PostIntegrationValidation --> Escalated: regression or conflict
    Failed --> Escalated
    Escalated --> Ready: owner resolves / requeues
    Completed --> [*]
```

### 7.4 Required sequence

1. Load project configuration and governing documentation.
2. Validate repository path, current branch and worktree state.
3. Verify target branch is exactly the configured protected development branch.
4. Validate task scope and policy.
5. Create task branch and isolated worktree.
6. Build a task context pack containing only relevant documentation and requirements.
7. Start Claude implementation.
8. Capture stdout, stderr, exit code, process metadata and structured output where supported.
9. Inspect diff and changed paths.
10. Run deterministic build and tests.
11. If failures occur, prepare evidence-based repair instructions and retry within budget.
12. Run Codex review against the task, diff and test evidence.
13. Resolve findings through a new implementation attempt; never silently waive critical findings.
14. Re-run all required checks after any repair.
15. Prepare an integration candidate targeting the configured development branch.
16. Validate the candidate in an isolated worktree and record the result.
17. Stop before committing, merging or pushing until the owner explicitly authorizes that Git mutation.
18. Record completion evidence and preserve artifacts.
19. Clean up worktree only after verifying no uncommitted user data and preserving required logs/artifacts.

## 8. Task contract

A task must be represented as structured data. Minimum fields:

```json
{
  "taskId": "stable-id",
  "projectId": "nova-os",
  "title": "Short imperative title",
  "objective": "Observable outcome",
  "baseRef": "worktree-enable-windows-targeting",
  "allowedPaths": ["src/**", "tests/**"],
  "forbiddenPaths": [
    "Documentation/Technical/VISION_BASELINE.md",
    ".github/workflows/**"
  ],
  "acceptanceCriteria": [
    {
      "id": "AC-001",
      "description": "A specific verifiable condition",
      "verification": "dotnet test"
    }
  ],
  "requiredChecks": ["build", "unit-tests", "independent-review"],
  "retryBudget": 3,
  "status": "Ready"
}
```

The actual schema must be versioned. JSON shown here is illustrative and must be validated before implementation.

## 9. Persistence model

Minimum entities:
- `Projects`
- `Tasks`
- `TaskAttempts`
- `AgentRuns`
- `ExecutionEvents`
- `EvidenceItems`
- `Artifacts`
- `PolicyDecisions`
- `Workspaces`
- `Commits`
- `SchemaMigrations`

Every state transition must be persisted transactionally. Events should be append-only; current state may be a materialized view. Secrets must never be written to event payloads or logs.

Each agent run records:
- agent type and CLI version;
- selected model/profile name if safely observable;
- FreeLLMAPI endpoint identifier (not secret);
- start/end timestamps;
- exit code and termination reason;
- prompt/context artifact references;
- stdout/stderr artifact references;
- usage metadata only if actually supplied by the CLI/gateway;
- files changed and diff hash.

## 10. FreeLLMAPI integration

Current known configuration:
- Host: Windows.
- Endpoint: `http://localhost:31415`.
- Claude Code and Codex CLI are already configured to use FreeLLMAPI.

Integration requirements:
- Do not overwrite working CLI settings.
- Do not print API keys or tokens.
- Do not persist secrets in JSON, logs, command-line arguments or SQLite.
- Read existing configuration without changing it.
- Offer a connection diagnostic that distinguishes gateway reachability from actual CLI execution.
- Verify the exact endpoint and model configuration from the user's existing setup.
- Use CLI adapters for agent execution; do not bypass the CLI by calling a guessed provider API.
- If the gateway exposes a health or model-list endpoint, discover and validate it from existing FreeLLMAPI documentation/configuration. Do not guess endpoint paths.
- Do not claim token usage or balance is available unless the gateway exposes it.

## 11. Project profiles

Each project has an explicit profile:
- repository path;
- canonical remote;
- permitted target branch;
- solution/project paths;
- build commands;
- test commands;
- protected paths;
- documentation entry points;
- task scope defaults;
- artifact retention policy.

Initial project profile: `Nova-OS`.

Required Nova-OS values:
- repository: `KubiikSvK/Nova-OS`;
- target branch: `worktree-enable-windows-targeting`;
- never use `main`;
- frozen baseline path: `Documentation/Technical/VISION_BASELINE.md`;
- current project status documentation must be discovered from the branch before work starts.

The Autopilot must fetch/read the explicit branch. Never silently fall back to repository default branch.

## 12. UI surfaces

MVP UI:
1. **Overview** — gateway, CLI adapters, Git and build environment health.
2. **Projects** — configured projects and repository status.
3. **Task Queue** — ready/running/review/blocked/completed tasks.
4. **Task Detail** — objective, criteria, current phase, agent runs, diff and evidence.
5. **Activity** — chronological event timeline.
6. **Policy & Approvals** — policy decisions and escalations.
7. **Settings** — paths, budgets, timeouts and agent roles; secrets handled by OS credential storage.

A headless mode is required for automated tests and future scheduling. Do not put orchestration logic in the UI.

## 13. Observability

All operations emit structured events with:
- timestamp (UTC);
- correlation ID;
- project ID;
- task ID;
- attempt ID;
- component;
- severity;
- event name;
- safe structured properties.

Use redaction before persistence and display. Never log environment variables wholesale, command lines containing secrets, full credential files or raw authentication headers.

## 14. Reliability requirements

- Cancellation must terminate the child process tree, not only the parent.
- Process output must be drained asynchronously to avoid deadlocks.
- Long-running operations must not block UI threads.
- Every process must have timeout and cancellation behavior.
- Startup recovery must identify interrupted tasks and reconcile Git/worktree state.
- Cleanup must be ownership-checked and path-contained.
- Disk-space checks must precede large builds.
- A task must not be marked complete from an agent message alone.
- All acceptance criteria must have recorded evidence.
- Integration must be atomic or recoverable.
- Retry loops must be bounded and detect repeated identical failures.

## 15. Future extension points

- Additional coding agents.
- Remote Windows build workers.
- VM-based Windows installation validation.
- Parallel independent tasks with conflict-aware scheduling.
- Project-specific skills and task templates.
- NØVA Developer Dashboard.
- Shared NØVA Platform package distribution.
- Runtime Autopilot as a separate product with separate permissions.

These are extension points, not MVP commitments.
