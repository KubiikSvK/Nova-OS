# Known Gaps and Recommended Roadmap

This document is an engineering prioritization based on the audited source branch. It is not a promise that each item has already been implemented.

## 1. Critical correctness and architecture gaps

| Priority | Area | Verified observation | Recommended action |
|---|---|---|---|
| P0 | Wizard UI composition | `BuildWizardPage` contains a nested Frame, but audited code-behind does not navigate it to step pages | Resolve intended content architecture; make step rendering explicit and test navigation |
| P0 | Edition correctness | Build step uses selected index with fallback to index 1 | Discover standard Windows 11 Pro by metadata; reject Home/Pro N/unsupported editions |
| P0 | Source safety / workspace | Build uses random temp directory and deletes it in finally | Implement stable project-owned workspace and recovery before relying on repeatable builds |
| P0 | DISM lifecycle | No durable mount journal/recovery flow is shown | Track mount ownership, operation state and cleanup/recovery |
| P1 | Build process control | No complete user cancellation/timeout/live DISM log stream in current build step | Introduce a process runner abstraction with cancellation, timeout and structured progress |
| P1 | Output/tool discovery | oscdimg path is hardcoded | Discover/configure ADK tools and validate versions |
| P1 | Source download UX | Fido download requires user destination directory and filename | Implement accepted project workspace auto-destination |
| P1 | Persistence consistency | Index save errors are swallowed; important property handlers use fire-and-forget saves | Structured save results, serialized writes and awaited persistence |
| P1 | Wizard rollback | Step lifecycle hooks may mutate state before a later save failure; rollback only restores current step fields | Define transactional transition semantics |
| P1 | Cross-app contracts | Several models/services are mirrored across apps | Define canonical shared contracts and compatibility/versioning |
| P2 | Release validation | Runtime build/installation/provisioning not proven by source tests | Disposable VM end-to-end validation |
| P2 | Download resilience | Resume and free-space preflight are absent | Add only after safe staging and recovery semantics are designed |
| P2 | Build reproducibility | Manifest does not capture all source/tool/settings provenance | Extend manifest with reproducibility metadata |

## 2. Wizard-specific observations

### Current implementation
- Four step identifiers exist.
- Step instances are resolved from DI and held by WizardViewModel.
- Forward navigation validates the current step.
- Step exit and target enter hooks run.
- A semaphore prevents overlapping navigation attempts.
- Project current step is persisted.
- Save failure reverts current step/index/project step.
- Completion step reports output path, size and SHA-256 when the output exists.

### Gaps
- `TotalSteps` is initialized to 5 while the actual `StepOrder` contains 4 entries. The display progress uses `StepOrder.Count`, but the exposed property is inconsistent.
- `FinishWizardAsync` sets project status to `Configured`; this can overwrite a meaningful build-completed status.
- `CancelWizard` is a no-op in the ViewModel; the page navigates directly to Dashboard without a confirmation/operation guard.
- A failed save does not roll back side effects performed by `OnExitAsync` or `OnEnterAsync`.
- Deep-link navigation and step initialization need tests for both new and resumed projects.
- The nested WizardFrame content relationship needs clarification.
- Current step validation and UI binding behavior must be tested at runtime.

## 3. Recommended phase order

### Phase A — WIZ-00: architecture and state audit
- Map actual top-level and nested navigation.
- Decide whether steps are nested Pages, UserControls or a single content view.
- Define state ownership and project lifecycle.
- Specify transition transaction/rollback behavior.
- Add tests for initialization, resume, back/forward and failed persistence.
- Do not refactor unrelated code.

### Phase B — WIZ-01/02: source workflow and persistence
- Unify source selection/inspection state ownership.
- Ensure local ISO remains untouched.
- Await all important saves.
- Define source metadata schema and validation.
- Remove or retire duplicate standalone source/download flows only after references and UI entry points are confirmed.

### Phase C — ProjectWorkspaceService
- Stable workspace per ProjectId.
- Dedicated source/media/mount/log directories.
- Workspace manifest and operation journal.
- Ownership-safe cleanup.
- Recovery after process crash and interrupted DISM mount.
- Automatic Fido download destination in the project workspace.
- No destination directory/filename prompt for the Fido workflow.

### Phase D — Windows 11 Pro-only image preparation
- Inspect WIM/ESD metadata.
- Identify standard Windows 11 Pro by edition metadata.
- Explicitly exclude Home, Pro N and other editions.
- Export Pro to a separate working WIM.
- Verify export result and preserve original source.
- Test both WIM and ESD source variants.

### Phase E — Build engine
- Split pipeline into explicit steps with clear inputs/outputs.
- Use asynchronous process execution and live logs.
- Add cancellation, timeout and process-tree cleanup.
- Discover ADK/oscdimg tools.
- Add disk-space and output-path preflight.
- Persist progress and recovery state.

### Phase F — end-to-end release validation
- Run all automated tests.
- Build on supported Windows versions.
- Build a Pro-only ISO.
- Boot/install in a disposable VM.
- Verify first-run provisioning and Control Center.
- Verify protected components and Windows servicing.
- Archive build manifest and test evidence.

## 4. Do not implement prematurely

Avoid these shortcuts:
- assuming image index 1 is Pro;
- modifying the original ISO or source WIM;
- deleting a workspace without validating ownership;
- treating SHA-256 as proof of authenticity;
- claiming an MSIX is installed because it was copied into the image;
- claiming every catalog entry is applied because a tweak definition exists;
- hiding DISM output or ignoring exit codes;
- adding pause/resume before cancellation and crash recovery are correct;
- deleting legacy ViewModels before tracing all references and DI registrations.

## 5. Release readiness

The product is not ready for a production ISO release until the P0 items are resolved and the full installation path is tested on a disposable VM. The existing code and unit tests provide a foundation, but source inspection and download tests do not establish that the generated image is installable or that all post-install features work.
