# WIZ-06 – Build Configuration

Status: IMPLEMENTATION AUDIT REQUIRED.

Inspect existing BuildConfigurationPage/ViewModel first. Do not assume features are missing or replace working code.

Verify supported profiles (historically Gaming, Gaming & Streaming, Everyday; confirm actual current profiles), source/edition dependencies, customization selections, output settings, validation, persistence, restore and summary.

Project-specific configuration must use project state as source of truth; do not introduce a second global configuration source.

Invalid combinations must be rejected before build. Changing source/edition must invalidate dependent choices when necessary. Defaults must be explicit and deterministic. Persisted values must be validated on restore.

UX must distinguish defaults from user choices, explain destructive options, avoid unnecessary technical jargon and localize all text.

Acceptance: project-scoped state, navigation persistence, pre-build validation, summary matches actual build inputs, tests cover validation/persistence/dependencies.
