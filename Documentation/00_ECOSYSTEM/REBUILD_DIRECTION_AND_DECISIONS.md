# Rebuild Direction & Architecture Decisions

**Status:** Working discussion / decision record  
**Last updated:** 2026-12-28  
**Applies to:** NØVA OS ecosystem  
**Branch:** `work`

> This document records the direction discussed on 28 December 2026. It deliberately separates confirmed principles from proposals that still need an explicit decision. It does not authorize implementation, repository creation, migration, commit, or push to another branch.

## 1. Why a rebuild is being considered

The current implementation has become difficult to use as a reliable foundation. The concerns raised during the discussion are:

- The working tree/repository has accumulated a very large amount of generated or build-related material (reported at roughly 2 GB).
- The current state is not providing a dependable, straightforward way to build and run the intended product.
- Errors, inconsistencies and typos have accumulated across the implementation.
- The amount of implementation has grown without producing a correspondingly usable end-to-end product.

These are the project owner's observations and motivation for reconsidering the implementation. They are not a fresh independent audit of every file or build target.

The proposed response is to consider a clean implementation baseline rather than continuing to extend a codebase whose current state is not trusted. This is not a decision to discard the product vision, specifications, design work or validated architectural knowledge.

## 2. Preserve product knowledge; reassess implementation

A rebuild must distinguish three things:

1. **Product requirements** — what NØVA OS and its applications must do.
2. **Architecture and engineering constraints** — ownership, boundaries, security, compatibility and quality rules.
3. **Existing implementation** — source code, project layout, dependencies, generated files and build artifacts.

The first two remain valuable inputs. The third must be evaluated independently and must not be copied into a clean implementation merely because it already exists.

Existing documentation is the source of product and architecture knowledge, but its status labels remain authoritative: a specification or target design is not proof of working functionality.

## 3. Principles to carry into the new baseline

- Start from a clean, reproducible workspace.
- Keep generated output and local machine state out of source control. Build artifacts, caches, temporary files and local IDE state must not become part of the product source.
- Make the first implementation small enough to build, launch and verify end to end.
- Add capabilities in working vertical slices rather than creating large amounts of disconnected scaffolding.
- Every visible feature must have real behavior; do not present placeholders or simulated success as implemented functionality.
- Keep application-specific business logic inside the application that owns it.
- Extract shared code only when the responsibility and behavior are genuinely common and there is a real consumer.
- Prefer explicit contracts, versioning, observable operations, cancellation and recoverable errors.
- Preserve security and provenance requirements; do not trade them away for speed or convenience.
- Keep documentation status honest: IMPLEMENTED requires evidence from a working implementation and verification.

## 4. Existing architectural boundaries remain the baseline

The existing distinction between **NØVA OS Shared Contracts** and **NØVA Platform Layer** remains intentional and should be preserved unless a concrete design review proves otherwise.

- **NØVA OS Shared Contracts** owns NØVA OS product-level data contracts and messages shared by Builder, Welcome and Control Center.
- **NØVA Platform Layer** owns product-neutral technical primitives that can serve more than one product.
- Neither layer should become a dumping ground for miscellaneous helpers.
- Builder, Welcome and Control Center retain ownership of their own UI, workflows, business rules and product-specific persistence.
- Platform must not depend on NØVA OS or Autopilot and must not contain their business logic.

This records continuity with the existing architecture, not a claim that every current project reference or module is correct or implemented.

## 5. Technology direction discussed — not yet approved

The discussion considered moving some components away from the current all-.NET/WinUI direction:

| Area | Direction discussed | Status |
|---|---|---|
| Builder | Rust was considered as a possible implementation language | DECISION REQUIRED |
| Control Center | Rust was considered as a possible implementation language | DECISION REQUIRED |
| Welcome | Keeping C#/.NET was considered | DECISION REQUIRED |
| Windows provisioning and servicing | PowerShell was considered as the Windows-native execution/provisioning layer | DECISION REQUIRED |
| Shared technical capabilities | Keep language-appropriate implementations behind stable, documented contracts; do not assume a Rust library can be consumed directly by C# | DESIGN PRINCIPLE |
| UI framework | Must be evaluated separately from the language choice, including maintainability, accessibility, Windows integration, memory use and development cost | DECISION REQUIRED |

Rust is not automatically a performance, memory or reliability guarantee. The selected UI framework, process boundaries, runtime model and implementation quality matter. A small representative prototype and measurements should inform the decision before the stack is frozen.

PowerShell is a candidate for Windows-native servicing and provisioning tasks; it does not imply that all application logic should be written in PowerShell.

## 6. Repository and workspace organization — not yet approved

The discussion considered separating major components into independent repositories, while also considering a coordinated workspace containing the ecosystem's components.

A possible conceptual workspace was:

```text
NØVA OS/
  Platform/
  Shared/
  Scripts/
  Builder/
  Welcome/
  Control Center/
  Website/
```

This is a discussion aid, not an approved directory layout or repository plan. In particular:

- It is not yet decided whether each component should have its own Git repository.
- It is not yet decided whether Platform and Shared should be separate repositories, packages or source projects.
- A dedicated Scripts area/repository for PowerShell scripts, manifests and configuration was discussed as a possibility.
- Website ownership and release coupling need to be decided separately.
- Repository boundaries must account for independent releases, shared dependency versioning, CI, access control and the practical cost of coordinating changes.

Do not create repositories or migrate files until this decision is recorded.

## 7. First implementation strategy

The first goal after architecture decisions should be a genuinely runnable product slice, not a large solution skeleton.

For Builder, the long-term product requirement remains a complete Windows installation-media pipeline. The first milestone should be a narrow, real, testable slice that establishes the application foundation and proves the source-media workflow. It must not redefine Builder as an ISO viewer or reduce the intended product scope.

The existing Builder specification remains the authority for the complete target capability, including source acquisition/selection, inspection, trust/integrity checks, supported offline customization, output creation and validation, and bootable USB workflows.

Implementation should expand from the first verified slice toward the full pipeline, with each increment buildable and demonstrable.

## 8. Decisions still required before implementation

The following questions must be resolved explicitly:

1. Which language and UI framework will Builder use?
2. Which language and UI framework will Control Center use?
3. Will Welcome remain C#/.NET, and what integration boundary will it use?
4. Which Windows operations belong in PowerShell, and how will they be invoked, constrained, logged and tested?
5. Which components receive independent Git repositories, and which remain in a coordinated workspace?
6. How will Shared Contracts and Platform capabilities be versioned and distributed across language and repository boundaries?
7. What is the exact first runnable Builder milestone and its acceptance criteria?
8. What source-control and build-output rules define the clean baseline?

Until these questions are decided, proposed languages, frameworks, repository layouts and package-distribution mechanisms must remain proposals rather than canonical architecture.

## 9. Working sequence

1. Reconcile the product requirements and architecture already documented with the current rebuild direction.
2. Record explicit decisions and unresolved questions; do not silently convert ideas into requirements.
3. Select the technology and UI approach using a small representative prototype where useful.
4. Decide repository boundaries and cross-repository contract distribution.
5. Establish a clean source-control and build baseline.
6. Implement the first runnable Builder slice.
7. Expand toward the complete Builder pipeline, then continue with the other products according to their dependencies.

## 10. Change control

This record captures the discussion on 28 December 2026. It does not supersede the detailed product specifications, Shared Contracts specification, Platform specification, security requirements or engineering governance documents.

When a decision is made, update the relevant canonical specification and this record. When implementation begins, update implementation status only with concrete paths and verification evidence.

No implementation, repository creation, migration, commit to `main`, or push to `main` is authorized by this document.


## 11. Builder implementation sequencing — desktop shell first

The 28 December discussion clarified the preferred implementation sequence for a solo developer. The intended approach is to establish the complete, runnable desktop application structure before implementing the full set of product capabilities.

This is a sequencing decision for the Builder implementation, not a decision to build a non-functional visual mockup.

### 11.1 Build the application shell and user-facing structure first

- Create a real, launchable Windows desktop application with the intended NØVA Builder visual identity.
- Implement the main window, navigation, page layout, panels, dialogs, shared visual components and interaction patterns.
- Lay out the planned Builder screens and their relationships so the product can be launched, explored and evaluated as a coherent application.
- Use clearly identified placeholders for capabilities that are not implemented yet. A placeholder must never report simulated progress, successful work or a completed operation.
- Implement the UI state model needed to represent idle, ready, running, progress, cancellation, success, warning and failure states.
- Keep the UI responsive and design long-running operations around asynchronous execution, progress reporting, cancellation and structured errors.

### 11.2 Add real functionality page by page

Once the shell and screen structure are in place, implement capabilities in small, verifiable increments and connect each capability to its intended page or workflow.

- Replace a placeholder only when the corresponding real use case is implemented and can be verified.
- Keep business rules, orchestration and Windows operations outside UI code-behind.
- Define the application-facing interfaces and state transitions needed by the UI, without prematurely building a large framework or speculative abstraction layer.
- Each increment must build, launch and demonstrate real behavior. Prefer a complete small workflow over many disconnected backend modules or inert UI controls.
- Keep tests for domain and application behavior independent of the GUI wherever practical.

### 11.3 First milestone and guardrails

The first milestone is a complete, navigable, runnable Builder shell with its planned screen structure and honest placeholder states, plus at least one small real end-to-end workflow that proves the UI-to-application boundary.

The shell may be visually broad while the underlying capabilities are delivered incrementally. The product must not imply that the full Windows media pipeline is already operational.

This approach is preferred for the current solo-development context because it provides a stable, visible product structure early, reduces repeated UI reconstruction, and allows functionality to be delivered in focused page/workflow increments. It does not remove the need to design and test the domain/application logic separately.

This section does not select a programming language or UI framework. Those remain subject to the technology decision in Section 5 and Section 8.
