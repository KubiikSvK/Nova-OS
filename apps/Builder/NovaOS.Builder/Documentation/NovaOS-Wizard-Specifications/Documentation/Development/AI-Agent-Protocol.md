# Nova OS – AI Agent Development Protocol

## Role and ownership
The main agent is the lead engineer and owns repository understanding, coordination, implementation, integration, validation and final reporting. Subagents may perform independent research, architecture review, security review, test design and code review.

## Mandatory start
1. Run `git status --short`; preserve all existing uncommitted changes.
2. Read the selected specification and relevant standards.
3. Inspect actual source, DI, navigation, ViewModels, services, persistence, localization and tests.
4. Classify each requirement: already implemented and verified / implemented but not verified / missing / blocked.
5. Identify dependencies and integration boundaries before editing.

Do not trust old reports or documentation as proof of current code behavior.

## Subagents
Prefer read-only parallel agents. Do not let multiple agents edit the same production files. Assign explicit ownership if parallel editing is necessary. Main agent must inspect and integrate findings. Avoid excessive agents.

## Implementation
- Work in small, coherent increments.
- Follow existing architecture unless a concrete defect justifies change.
- Avoid unrelated refactors, duplicate services and duplicate sources of truth.
- Keep UI, ViewModels, services, models and shared contracts appropriately separated.
- Propagate cancellation through long-running operations.
- Use async I/O; avoid blocking calls.
- Do not swallow unexpected exceptions.
- Do not hardcode user-facing strings.
- Do not add dependencies without justification and license review.

## Verification loop
Implement → build → focused tests → broader tests → static review → independent review → fix → rerun relevant checks → inspect complete diff → update status. Repeat until acceptance criteria have evidence and no known blocking defects remain.

Absolute certainty is impossible. The required standard is no known unresolved blocking defects, verified acceptance criteria, passing relevant tests, and explicit disclosure of remaining risks.

## Evidence
Claims require evidence. Report exact commands and results. A build does not prove runtime correctness. Mocked tests do not prove live endpoint compatibility. Never claim tests were run if they were not.

## Definition of Done
- All in-scope requirements implemented or explicitly blocked.
- Acceptance criteria backed by evidence.
- Affected projects build.
- Relevant tests pass.
- Changed code and complete diff inspected.
- Review findings resolved or disclosed.
- User-facing strings localized.
- Documentation reflects actual behavior.
- `git diff --check` passes.
- Git status and diff summary reported.
- Protected areas and unrelated changes untouched.

READY FOR REVIEW is not APPROVED. Only the user approves a phase.

## Git safety
Never commit or push without explicit authorization. Never use `git add -A` blindly. Never reset, clean, checkout or revert user changes. Do not claim a push succeeded without evidence.

## Protected path
`NovaOS.Builder/Documentation/Vision/`
Do not read, edit, move, rename, delete, regenerate or otherwise touch this directory. Stop and report if a task appears to require it.

## Final report
Include outcome, requirement/evidence matrix, files created/modified, architecture, tests, builds, subagents/findings, localization, risks/unverified behavior, `git status --short`, `git diff --stat`, `git diff --check`, and next-phase recommendation. Do not begin the next phase.
