# WIZ-00 – Wizard Architecture and State Audit

Status: AUDIT REQUIRED. Primarily read-only; do not refactor for appearance.

Inspect actual routes, wizard pages/ViewModels, project lifecycle, state ownership, persistence/serialization, forward/back navigation, deep links, validation lifecycle, cancellation, DI, error presentation, localization and tests.

Map the real end-to-end flow:
1. Wizard entry/project selection.
2. Windows source selection.
3. Source inspection and metadata persistence.
4. Build configuration.
5. Build execution/ISO creation.
6. Completion.
7. Reopen/resume behavior.

For each step record route, view, ViewModel, services, state read/written, validation, persistence and failure paths.

Acceptance: distinguish top-level routes from nested wizard pages; identify the single source of truth for project state; document transitions, risks and actual component relationships. Deliver Mermaid flow, route/component table, state and persistence maps, risk register and recommended phase order.
