# NØVA Development Autopilot --- Product Blueprint

## 1. Mission

Autopilot is an independent development automation product. It should
take a defined engineering task, understand the repository and
constraints, plan work, delegate to agents, execute real tools, verify
results, repair failures within limits, and persist evidence so work can
resume after interruption.

It is not a chat window that merely describes work. Its value is
verified execution.

## 2. Product operating model

-   A human provides a task/specification and project context.
-   Autopilot validates scope, policy and available providers.
-   A lead/orchestrator creates a plan and chooses agent roles
    dynamically.
-   Agents execute bounded tasks in isolated workspaces/worktrees.
-   Runtime captures stdout, stderr, exit codes, cancellation and
    timeout.
-   Verification runs build/tests and checks expected outputs.
-   Repair cycles are bounded and evidence-driven.
-   State, outputs, decisions and evidence are persisted.
-   The operator can inspect actual progress and resume after restart.

## 3. Dynamic multi-agent design

Do not hard-code a fixed team size. The orchestrator selects roles and
parallelism based on task decomposition, dependencies, risk, provider
capability and available resources.

Possible roles include: - Technical lead / planner - Architect -
Implementer - Test engineer - Security specialist - Reviewer -
Documentation specialist

Roles are task assignments, not necessarily separate products or
permanent agents. Agent capabilities must be registered and validated
before use.

## 4. Provider policy

FreeLLMAPI is the required default gateway for cloud providers in the
current project context. No paid API or paid fallback is permitted by
default. If gateway, model, quota or CLI availability fails, the
workflow must stop or pause in a persisted Blocked state, preserve
evidence and report the exact blocker. Ollama/LM Studio are optional
only when explicitly configured.

Provider routing must be observable. Do not silently route around
policy.

## 5. Runtime requirements

-   Execute actual supported CLI agents.
-   Capture stdout/stderr incrementally.
-   Record process ID where safe, exit code, start/end timestamps and
    cancellation reason.
-   Enforce timeouts and cancellation.
-   Use a secure environment allowlist and redact secrets.
-   Use isolated workspace/worktree per task where supported.
-   Preserve user changes and avoid destructive Git operations.
-   Never commit, push, merge or publish without explicit authorization.

## 6. Workflow lifecycle

A conceptual lifecycle:
`Intake → Validate → Plan → PrepareWorkspace → Delegate → Execute → Verify → Repair (bounded) → Integrate (authorized) → FinalVerify → Record`.
Terminal outcomes include `Completed`, `Failed`, `Blocked`, `Cancelled`.
The exact persisted state machine is owned by implementation contracts.

## 7. Web and desktop operator experience

The later product direction includes a rich dashboard for: - Command
Center / overall workflow status. - Agent Hub with role, capability,
provider and skill state. - Workflow timeline and dependency graph. -
Live terminal/stdout/stderr. - Task and execution history. - Project
explorer. - Skills center. - Provider availability and policy. -
Build/test results and evidence. - Settings and audit trail.

The earlier M1 planning snapshot described a control-loop MVP without
Web API, Web UI or separate orchestration service. Treat that as a
milestone-specific scope, not as a contradiction to the later
full-product direction. Do not implement future UI/API requirements
inside an earlier milestone without an explicit scope change.

## 8. Dashboard architecture target

Where the full dashboard is implemented: - Frontend: React +
TypeScript + Vite. - UI foundation: Tailwind CSS + shadcn/ui (validate
current adoption before adding). - Real-time updates: SignalR. -
Workflow graph: React Flow. - Terminal display: xterm.js. - Code
editing: Monaco Editor only where editing is genuinely required. -
Charts: Recharts where metrics add value. - Backend: ASP.NET Core .NET
10. - Frontend never launches processes or stores provider secrets;
backend owns runtime and policy.

These are target technology choices from project discussion, not a
verified package manifest.

## 9. Persistence and recovery

Persist: - Workflow and task state. - Agent assignment and
provider/model metadata. - Skill versions and validation results. -
Execution start/end, exit codes and process outcomes. - stdout/stderr or
durable references to output artifacts. - Verification results and
evidence. - Retry/repair lineage. - Operator actions and approvals. -
Workspace/worktree identity.

After restart, recover a truthful state. Never mark a task successful
merely because the process disappeared.

## 10. Acceptance criteria

-   A real workflow can be submitted and persisted.
-   Skills load from disk and validate safely.
-   Agent registry reports real availability, not hardcoded health.
-   Delegation follows task dependencies.
-   Runtime executes a real configured CLI through policy enforcement.
-   Output is streamed and durably recorded.
-   Build/test verification is real.
-   Failure and blocked states retain diagnostic evidence.
-   Restart restores workflow and execution history.
-   UI displays backend state rather than fabricated sample data.
