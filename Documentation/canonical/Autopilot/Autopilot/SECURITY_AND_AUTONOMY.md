# NØVA Development Autopilot — Security & Autonomy Policy

**Document ID:** NOVA-AUTO-SEC-001  
**Status:** Required design policy  
**Version:** 1.0

## 1. Security objective

Autopilot is allowed to make broad source-code changes inside a task workspace. It is not allowed to turn model-generated instructions into unrestricted access to the user's computer, credentials, repositories or operating system.

The security model is based on least privilege, explicit workspace boundaries, auditable decisions and recoverability.

## 2. Trust boundaries

1. **User / product owner** — owns product decisions and protected resources.
2. **Autopilot core** — enforces policy; it is not trusted to infer permission from agent text.
3. **Agent process** — untrusted code assistant; output is data, not policy.
4. **FreeLLMAPI** — external model gateway; may be unavailable, misconfigured or return untrusted content.
5. **Repository/worktree** — controlled development data.
6. **Windows host** — protected user environment; not an agent sandbox.
7. **Build tools** — execute project code and therefore are potentially dangerous.

Prompt injection in repository files, issues, comments, documentation or agent output must never override system policy.

## 3. Autonomous permission classes

### Class A — permitted automatically inside task workspace

- Read project files within configured repository.
- Create/edit/delete files inside the task worktree, subject to protected path rules.
- Run configured build and test commands.
- Run Git status/diff/log and create task branches.
- Prepare local commits on task branches after policy checks; creating the commit still requires explicit owner authorization.
- Retry bounded implementation and test failures.
- Generate documentation and tests within allowed paths.
- Produce reports and artifacts.

### Class B — permitted only when explicitly configured for a project

- Install project-local NuGet packages.
- Restore packages from configured package sources.
- Run repository-defined scripts.
- Access network resources required by approved build/test commands.
- Run integration tests that start local services.
- Create or update project-specific tool manifests.

### Class C — always requires explicit owner authorization

- Modify `main` or any protected/default branch.
- Change frozen vision or accepted product decisions.
- Push commits, create releases, publish packages or upload ISO artifacts.
- Delete repositories, branches, worktrees not created by this Autopilot, or user data.
- Modify host firewall, Defender, UAC, execution policy, services, scheduled tasks, registry or security controls.
- Change BIOS/UEFI, firmware, drivers or hardware configuration.
- Access unrelated folders, browser profiles, email, personal files or credentials.
- Change FreeLLMAPI credentials or rewrite Claude/Codex user configuration.
- Run commands with elevated privileges.
- Execute destructive commands outside the task workspace.
- Accept licensing, legal or financial terms.

No prompt or agent response can grant Class C permission.

## 4. Protected NØVA OS rules

For `KubiikSvK/Nova-OS`:
- Only use `worktree-enable-windows-targeting` as the base/integration branch unless the owner explicitly changes this policy.
- Never checkout, reset, merge into or push `main`.
- Do not edit `Documentation/Technical/VISION_BASELINE.md`.
- Do not alter baseline semantics through generated docs or indirect replacements.
- Treat frozen product decisions as requirements, not suggestions.
- If a task conflicts with the baseline or later explicit product decisions, stop and create an escalation.
- Do not implement offline ISO tweaks that belong to Welcome Engine or Control Center runtime configuration.
- Preserve Windows security, update, servicing and recovery invariants.
- Do not run DISM against the host operating system. DISM work must target an isolated, application-owned image/workspace.
- Do not claim VM or runtime validation unless it actually ran and evidence exists.

## 5. Workspace isolation

- Autopilot must use a configured root directory dedicated to its workspaces.
- Resolve canonical paths and verify containment before every file operation.
- Refuse symlinks/reparse points that escape the workspace boundary.
- Create one task branch and worktree per active task.
- Never use the user's primary working directory as an agent write directory.
- Before creating a worktree, verify base branch and clean/dirty status.
- If the source repository is dirty, do not stash, reset or clean it automatically. Report and stop.
- Cleanup only worktrees whose ownership metadata matches the Autopilot database.
- Preserve failed workspaces until logs and recovery state are captured.

## 6. Process execution

- Use `ProcessStartInfo.ArgumentList`, not shell-concatenated command strings.
- Set an explicit working directory.
- Use a controlled environment-variable allowlist.
- Do not inherit unnecessary credentials or secrets.
- Drain stdout and stderr asynchronously.
- Enforce timeout, cancellation and process-tree termination.
- Capture executable path, version, start/end time and exit code.
- Do not invoke PowerShell with unrestricted interpolated agent-generated strings.
- Any command proposed by an agent must be classified and checked by policy before execution.
- Build commands should come from project configuration, not arbitrary agent instructions.

## 7. Secret handling

- Prefer Windows Credential Manager or DPAPI-backed secret storage.
- Never commit credentials.
- Never put secrets in task prompts, logs, crash reports, command-line arguments or SQLite.
- Redact known secret patterns and configured secret values before display/persistence.
- Do not read credential files merely to display them.
- Do not rotate or modify existing FreeLLMAPI/CLI credentials.
- A gateway diagnostic must avoid echoing authorization headers.

## 8. Agent output is untrusted

Agent output can contain:
- false claims;
- malicious instructions copied from repository content;
- unsafe commands;
- fabricated test results;
- requests to widen permissions;
- instructions to modify policy.

Treat all of it as untrusted data. Only the policy engine can authorize actions. Verification comes from independently executed tools and captured evidence.

## 9. Review and integration gates

Required gates:
1. Scope check: changed paths are allowed.
2. Diff check: no forbidden path or suspicious generated/binary change.
3. Build check: configured command executed and exit code recorded.
4. Test check: configured test suite executed and results parsed.
5. Review check: independent Codex review completed, or explicit policy-defined reviewer fallback.
6. Finding check: no unresolved critical/high findings.
7. Revalidation: tests rerun after every repair.
8. Integration check: target branch unchanged unexpectedly and merge is conflict-free.
9. Post-integration build/test: required checks pass again.

Codex approval alone is insufficient. A build passing alone is insufficient. Passing gates authorizes preparation of an integration candidate, not a commit, merge or push. Those Git mutations require explicit owner authorization.

## 10. Retry and circuit-breaker policy

Initial defaults (configurable):
- Maximum implementation attempts per task: 3.
- Maximum review-repair cycles: 2.
- Maximum agent wall time per attempt: 45 minutes.
- Maximum total task wall time: 3 hours.
- Stop after 2 identical failure signatures.
- Stop on repeated process crash, gateway auth error or workspace integrity failure.

These are conservative initial defaults, not claims about provider quotas. Token/cost budgets should be enforced only when reliable usage data is available.

## 11. Recovery

On startup:
- Find tasks in non-terminal states.
- Verify each task worktree and branch.
- Reconcile last persisted event with actual Git state.
- Detect orphaned child processes where possible.
- Do not resume an agent automatically if the prior run ended ambiguously.
- Mark task `NeedsRecovery` and present evidence.
- Never discard uncommitted changes during recovery.

## 12. Escalation conditions

Escalate immediately when:
- task scope conflicts with frozen vision or approved product decisions;
- protected files are touched;
- an agent requests elevated privileges;
- a command escapes workspace boundaries;
- source repository has unexpected user changes;
- build/test infrastructure is missing or unreliable;
- reviewer findings are contradictory or cannot be resolved;
- merge conflicts affect unrelated work;
- a required validation would alter the host or external systems;
- repeated failure budget is exhausted.

Autonomy is preserved for ordinary coding decisions. Escalation is reserved for risk, ambiguity, policy conflicts and product-owner decisions.
