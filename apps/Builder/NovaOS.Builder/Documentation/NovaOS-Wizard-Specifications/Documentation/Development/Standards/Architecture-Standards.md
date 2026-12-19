# Nova OS – Architecture Standards

Projects: NovaOS.Builder, NovaOS.ControlCenter, NovaOS.Welcome, NovaOS.Shared.Contracts. Do not assume equal feature completeness.

## Responsibilities
- Views: presentation.
- ViewModels: presentation state and orchestration.
- Services: infrastructure and business operations.
- Models: domain/application state.
- Shared.Contracts: genuinely shared serialized/data contracts only.

Avoid business logic in code-behind, direct process/network/filesystem operations in ViewModels where services are appropriate, concrete service dependencies in ViewModels, duplicate sources of truth and unnecessary global mutable state.

## Wizard state
Every step defines entry requirements, state read/written, validation, exit conditions, failure behavior, persistence and navigation behavior. Navigation must not silently discard valid selections.

Project-specific configuration belongs to project state/service, not a global singleton. On restore, validate referenced files and derived metadata; invalidate stale dependent state.

Use interfaces at meaningful boundaries and existing DI conventions. Long-running operations must use async APIs, propagate CancellationToken, define lifecycle ownership, avoid blocking and avoid unobserved tasks.
