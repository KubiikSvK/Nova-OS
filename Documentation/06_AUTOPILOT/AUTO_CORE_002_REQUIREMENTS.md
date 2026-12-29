# AUTO-CORE-002 --- Skills, Agents, Orchestration & Execution History

## Source scope

This document captures requirements described in the 26 December 2026
implementation-context extract. It is a requirements reference, not a
declaration that all work passed or remains current.

## Required work areas

1.  **Skills Engine**
    -   Filesystem loader.
    -   `SKILL.md` parsing with YAML frontmatter.
    -   Validation and deduplication.
    -   Path traversal protection and symlink handling.
    -   List, detail, refresh, validate and search operations.
2.  **Agent Registry**
    -   Agent definition, role, capability, provider and status.
    -   Register, list, detail, validate and availability operations.
    -   Real health checks rather than static availability.
3.  **Multi-Agent Orchestrator**
    -   Workflow intake, planning, delegation, parallelism, retry and
        verification.
    -   Explicit `Completed`, `Failed` and `Blocked` outcomes.
4.  **Agent Runtime**
    -   Use existing `StreamingProcessRunner` / `SafeProcessRunner`
        infrastructure.
    -   Stream stdout/stderr.
    -   Capture exit codes.
    -   Support cancellation and timeout.
    -   Enforce FreeLLMAPI routing policy.
5.  **Scheduler integration**
    -   Wire scheduler to the state machine, including
        `Queued → PreparingWorkspace → Running`.
6.  **Execution History**
    -   Durable store, API and WebUI integration.
7.  **WebUI**
    -   Agent status, roles, capabilities and skills.
    -   Provider availability.
    -   Workflow timeline.
    -   Real process output and errors.
8.  **Built-in skills**
    -   Load the four initial skills from the `skills/` directory.
9.  **End-to-end verification**
    -   Host health.
    -   Skills API and four built-in skills.
    -   Registry and CLI availability.
    -   Test workflow through approval gate.
    -   Real agent through FreeLLMAPI.
    -   Durable output.
    -   Restart and history recovery.
10. Release build and manual smoke check.
11. Implementation report at
    `development/Autopilot/docs/AUTO-CORE-002-IMPLEMENTATION-REPORT.md`.

## Initial skill set identified in the source extract

-   `nova-agent-orchestration`
-   `nova-dotnet-architect`
-   `nova-security-baseline`
-   `nova-runtime-verification`

## Security and reliability notes

-   Treat skill files as untrusted input.
-   Validate frontmatter and required fields.
-   Prevent path traversal and unsafe symlink escapes.
-   Do not expose secrets in process output or logs.
-   Provider health must be tested against the actual configured
    endpoint/CLI.
-   Retry must be bounded and idempotency considered.
-   Workflow state must survive process and host restart.

## Evidence required before marking complete

-   Automated tests for parsing, invalid metadata, duplicate IDs,
    traversal and symlink cases.
-   Registry tests for registration, validation and availability.
-   Runtime tests for streaming, exit code, timeout and cancellation.
-   Orchestration tests for dependency ordering, parallel execution,
    retry caps and terminal states.
-   Persistence tests across restart.
-   E2E evidence with real provider execution, with secrets redacted.
