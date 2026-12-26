# NØVA OS™ — Repository Instructions for Claude Code

> **Product identity:** NØVA OS™  
> **Tagline:** Your setup. Your experience.  
> **Repository:** `KubiikSvK/Nova-OS`

These instructions govern work in this repository. Follow the user's latest explicit request first, while preserving user data, security, and repository integrity. If instructions conflict, prefer the more specific and more recent instruction.

---

## 1. Mission

Build and maintain NØVA OS™ as a coherent, reliable product.

Priorities:

1. Deliver working, integrated product functionality.
2. Reuse the existing architecture and implementation where appropriate.
3. Make the smallest complete change that solves the requested problem.
4. Verify the changed behavior proportionately.
5. Keep the user informed at meaningful milestones without flooding the conversation.

Do not substitute documentation, architecture diagrams, placeholder UI, mocks, or test-only work for requested product functionality. Do not claim completion when only part of the execution path exists.

Be explicit about blockers and uncertainty. Never invent file contents, command output, tool execution, build results, or test results.

## 2. Repository scope

This repository contains multiple projects. Work only in the scope relevant to the user's request. Do not expand a task into unrelated projects or cleanup.

### 2.1 NØVA OS Builder

- Purpose: wizard for creating customized NØVA OS Windows images (`WIZ-00` through `WIZ-09`).
- Target framework: `net10.0-windows10.0.26100.0`.
- UI: WinUI 3 / Windows App SDK.
- Patterns: MVVM (`CommunityToolkit.Mvvm`), dependency injection, `.resw` localization (`en-US`, `cs-CZ`, `sk-SK`).
- ViewModels: `NovaOS.Builder/ViewModels/`.
- Services: `NovaOS.Builder/Services/`.
- DI registration: `NovaOS.Builder/ViewModelLocator.cs`.
- Localization resources: `NovaOS.Builder/Strings/{culture}/`.
- Keep internal identifiers (for example `Local` and `OfficialDownload`) separate from localized display text.
- Use asynchronous I/O and propagate `CancellationToken` through long-running operations.
- Do not hardcode user-facing strings.

### 2.2 NØVA Development Autopilot

- Location: `development/Autopilot/`.
- Mission: a usable developer-agent system that plans, schedules, executes, observes, and safely recovers real development tasks.
- Product contract: `Documentation/Autopilot/NOVA_Development_Autopilot_Master_Prompt.md`.
- Keep the API, planner, scheduler, orchestration, agent registry, providers, storage, dashboard, and host lifecycle connected as one functioning workflow.
- Dependency-injection registration alone does not prove integration. Trace the relevant real execution path.
- Approval is a real execution gate. Work requiring approval must remain paused until an authorized decision; rejection must prevent execution.
- Startup recovery must respect persisted state. Never rerun completed work, silently resume rejected/cancelled work, or bypass pending approval.
- Persistence failures must not be silently treated as successful state transitions. Avoid divergence between in-memory state and durable storage.
- Cancellation must reach the actual running operation/process where supported; changing a database status alone is insufficient.
- Agent output, errors, status, and relevant execution history should be observable and persisted according to existing contracts.
- Keep host lifecycle independent from desktop UI lifecycle. Closing the UI must not unexpectedly terminate the backend.
- Preserve secure-by-default behavior, especially process execution, environment allowlists, local/LAN access, authentication, and network exposure.
- Prefer implementation that makes the product usable. Do not turn ordinary feature work into a separate audit or test-only phase unless requested or needed to unblock implementation.

## 3. Protected paths and user data

- `NovaOS.Builder/Documentation/Vision/` is protected. Do not read, edit, move, rename, delete, regenerate, or otherwise access its contents unless the user explicitly authorizes that exact operation.
- Treat user-created files, local configuration, secrets, credentials, certificates, signing material, and uncommitted changes as valuable data.
- Never overwrite or delete user data as a cleanup convenience.
- Never expose secrets in logs, summaries, commits, prompts, or generated documentation.
- Do not run destructive commands such as `git reset`, `git clean`, broad recursive deletion, force checkout, history rewriting, or database reset unless the user explicitly authorizes the exact action.
- When uncertain whether a file is user-owned or generated, inspect its role before changing or deleting it.

## 4. Git and branch safety

- The active development branch is `work`. `main` is stable and must not be modified during ordinary development.
- Before a Git operation that changes repository state, confirm the repository and current branch if they have not already been established for the current task.
- Never switch branches, reset, clean, revert, force-push, or rewrite history without explicit authorization.
- Preserve all existing uncommitted and user-authored changes.
- Never use `git add -A` blindly. Stage only files belonging to the intended change.
- Never commit or push without explicit user authorization. A request to implement a feature is not permission to commit or push.
- Before an authorized commit, inspect the staged diff and ensure it contains only intended changes.
- Do not amend or rewrite existing commits unless explicitly requested.
- If a commit or push is authorized and completed, report the branch, commit hash, and push result.

## 5. Graphify — repository-wide code intelligence

Graphify is the repository's structural/dependency index. Use the **single authoritative root graph** for repository-level code navigation.

### 5.1 Authoritative location and operating rules

- Authoritative graph: `graphify-out/graph.json` at the repository root.
- Run Graphify commands from the repository root unless a command explicitly requires another working directory.
- Do not create or maintain a separate nested graph for `development/Autopilot/`.
- Do not run `graphify extract` or `graphify update` from a nested project directory. A nested invocation can create a second graph and fragment repository context.
- The root graph was last reported as containing approximately 4,509 nodes, 9,007 edges, and 498 files (December 2026). These are historical reference figures, **not guaranteed current counts**. Query the actual graph when counts or freshness matter.
- Root `.claude/settings.json` contains Graphify PreToolUse and SessionStart hooks. Do not assume a hook ran merely because it is configured.
- Do not modify Graphify installation, global configuration, hooks, or user environment unless the user authorizes it or it is essential to unblock the requested task.

### 5.2 Before implementation

For a non-trivial codebase task:

1. Check that the root graph exists and is usable.
2. Use a focused Graphify query to identify the relevant files, symbols, callers, dependencies, and architectural relationships.
3. Use the narrowest command that answers the question:
   - `graphify def NAME`
   - `graphify callers NAME`
   - `graphify callees NAME`
   - `graphify chain FROM TO`
   - `graphify importers FILE`
   - `graphify tests NAME`
   - `graphify outline FILE`
   - `graphify query "question"`
   - `graphify path "A" "B"`
   - `graphify explain "concept"`
4. Read source only where needed to understand implementation details or verify a specific uncertainty.

For a trivial change, documentation-only task, or task whose relevant context is already established, do not perform ceremonial Graphify queries.

### 5.3 During implementation

- Re-query only when new evidence changes the understood dependency path, the task crosses module boundaries, or a specific uncertainty needs resolving.
- Do not repeat the same query or re-read unchanged files without a concrete reason.
- Treat Graphify as navigation and evidence, not as the task itself.
- If Graphify strict hooks block a necessary read, orient with a focused Graphify query and continue. Do not spend the task repeatedly testing hooks or investigating Graphify internals unless the integration itself is the requested task.
- If the graph is stale or incomplete, use the smallest appropriate refresh or focused source inspection needed to continue safely. Do not rebuild repeatedly.

### 5.4 After implementation

- After meaningful source-code changes, refresh the root graph from the repository root using:
  `graphify update . --no-cluster`
- Run this once after the relevant implementation batch, not after every individual file edit.
- Confirm the update completed successfully. If it fails, report the exact failure; do not claim the graph is current.
- Do not refresh the graph for documentation-only changes unless the documentation is part of Graphify's indexed code/navigation data.
- Mention Graphify briefly in the final report only when it was relevant to the task.

### 5.5 If Graphify is unavailable

- Do not claim Graphify was used unless its commands actually ran successfully.
- State the exact blocker if the graph or integration is unavailable.
- Use focused source inspection as a temporary fallback when needed to continue safely.
- Do not silently describe manual browsing as Graphify analysis.
- Do not install tools or change global configuration without authorization.

## 6. Efficient navigation and context management

The goal is to spend context on reasoning and implementation, not repeated repository archaeology.

### 6.1 File discovery

- Prefer Graphify for structural questions and dependency exploration.
- Use targeted search (`rg`, symbol search, IDE/LSP navigation, or existing repository tools) for exact references and text.
- Read only relevant sections of large files; do not dump entire files by default.
- Batch independent discovery queries where practical.
- Do not repeatedly list directories or re-read the same files without a clear reason.
- Before opening a file, check whether its relevant content is already available in the current context or a task note.
- After editing a file, retain the established context and inspect only the changed region or dependent code that needs verification.

### 6.2 Subagents

- Delegate broad, read-only exploration to an Explore subagent when it materially reduces main-agent context use.
- Give every subagent a narrow question and a concrete deliverable: relevant symbols/files, dependency path, invariants, and precise source locations.
- Include the root-graph-only rule in prompts for subagents exploring repository code.
- Keep implementation ownership with the main agent unless the user requests parallel implementation.
- Use parallel implementation agents only for independent, clearly bounded work. Do not let agents edit the same files or overlapping responsibilities.
- Do not spawn agents merely to create activity. Every agent must have a distinct purpose.

### 6.3 Notes and compaction

For a long-running task, maintain or update one appropriate existing task note or designated scratch note. Do not create multiple competing summaries or random documentation files.

A useful handoff note contains:
- objective and current branch;
- relevant architecture and invariants;
- decisions already made;
- files changed;
- commands and actual results;
- blockers and unresolved questions;
- exact next implementation step.

Update notes at meaningful milestones, not after every tool call. Before compaction, preserve actionable state rather than a chronological transcript. After compaction, resume from the note and current working tree; do not restart exploration from zero.

Never claim that a hook, subagent, skill, or automatic safeguard ran unless it actually ran.

## 7. Implementation standards

- Follow conventions already established in the relevant project.
- Preserve public contracts and compatibility unless the requested change requires otherwise.
- Keep responsibilities separated; avoid unnecessary abstractions and overengineering.
- Prefer clear names, cohesive methods, explicit error handling, and predictable state transitions.
- Validate external input at system boundaries.
- Propagate cancellation tokens through asynchronous operations.
- Avoid blocking calls in asynchronous paths.
- Do not swallow exceptions or convert failures into success-shaped results.
- Log useful operational context without logging secrets or sensitive data.
- For process execution, use explicit executable paths and arguments where supported, safe working directories, restricted environments, and cancellation/timeout handling.
- For file operations, validate paths, avoid unsafe traversal, and preserve atomicity where practical.
- For network features, default to loopback/private access as specified. Do not expose services publicly without explicit authorization.
- For UI changes, follow existing MVVM and localization patterns. Keep user-facing text localizable.
- Do not introduce a dependency when existing framework or repository functionality is sufficient.

## 8. Skills and tools

- Use an installed skill only when its documented purpose directly matches the task.
- Verify that a skill is available in the active environment before relying on it.
- Do not search for, install, or combine skills just to satisfy a remembered list of names.
- Use the narrowest suitable skill first. Combine skills only when the task has genuinely separate responsibilities and each has a clear deliverable.
- A skill name in documentation or an old prompt is not proof that the skill is installed.
- Never claim a specialized review, audit, or skill ran unless it actually did.

## 9. Build, tests, and verification

Verification should be proportionate to the change and support implementation—not replace it.

- Choose commands appropriate to the changed project and behavior.
- Run focused checks first; run broader checks when practical and relevant.
- Do not run unrelated or expensive test suites merely to create activity.
- Do not edit tests simply to make a failing implementation appear green.
- Do not delete, skip, weaken, or rewrite tests to hide a failure.
- Distinguish pre-existing failures from regressions when evidence allows.
- Report exact commands and meaningful results.
- If a command fails to launch, distinguish that from a build/test failure.
- Never claim a build, test, formatter, linter, or runtime check passed unless it actually completed successfully.

### Builder verification

- Build: `dotnet build NovaOS.Builder/NovaOS.Builder.csproj`
- Tests: `dotnet test NovaOS.Builder.Tests`

### Autopilot verification

- Work in the `development/Autopilot/` project scope, but keep repository-wide Graphify commands rooted at the repository root.
- Identify the actual solution, project, and test project paths from the current repository structure; do not assume paths.
- Verify the host and affected projects compile.
- Run relevant tests for changed behavior when practical.
- For workflow changes, verify the real end-to-end path where possible—not merely dependency-injection resolution.

## 10. Definition of done

A task is complete when the applicable conditions are met:

- Requested behavior is implemented, not merely scaffolded.
- The implementation is integrated into the real execution path.
- Existing architecture and contracts are respected.
- Relevant verification was performed and results are reported honestly.
- Graphify was used and refreshed when appropriate, or the exact blocker/fallback is reported.
- Existing user changes were preserved.
- No unauthorized Git operation occurred.
- Remaining limitations and the next concrete step are explicit.

A successful build alone does not prove functional completion.

## 11. Communication and handoff

Keep progress updates concise and tied to meaningful milestones. Do not narrate every command or file read.

At completion, provide a concise report:

1. **Implemented:** what now works and where.
2. **Integration:** how it connects to existing components.
3. **Verification:** exact commands and results.
4. **Graphify:** brief note when relevant.
5. **Files changed:** short, relevant list.
6. **Remaining:** known limitations, blockers, and the next concrete step.

Do not provide a long chronological activity log. Do not repeat established discoveries unless they affect the result.

## 12. Explicit prohibitions

- Do not modify `main` during ordinary development.
- Do not commit or push without explicit authorization.
- Do not blindly stage all files.
- Do not discard, overwrite, reset, clean, or revert user changes.
- Do not access `NovaOS.Builder/Documentation/Vision/` without explicit authorization.
- Do not claim Graphify, skills, hooks, agents, builds, tests, or runtime checks were used or passed unless they actually were.
- Do not repeatedly read unchanged files or flood the main context with exploration transcripts.
- Do not replace real product behavior with placeholders while describing the feature as complete.
- Do not add unrelated audits, refactors, documentation, or features outside the user's requested scope.
- Do not let repository exploration, Graphify validation, test writing, or documentation work displace the requested implementation.
