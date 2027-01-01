# Quality & Test Strategy

## Test pyramid

1.  Unit tests for deterministic logic.
2.  Component/service integration tests.
3.  Architecture/dependency tests.
4.  End-to-end tests for critical user journeys.
5.  Manual smoke and accessibility checks for platform-specific
    behavior.

## Product-specific focus

### Builder

Source inspection, hash semantics, profile application, image servicing
orchestration, cancellation, output validation, resume and cleanup
safety.

### Welcome

First-run detection, manifest compatibility, optional consent, install
provider verification, retry and persistence.

### Control Center

Provider failure, state accuracy, setting application, rollback, update
detection and diagnostics privacy.

### Autopilot

Skill parsing/security, agent registry, workflow transitions, dependency
scheduling, real process streaming, timeout/cancel, provider routing,
persistence/restart recovery, bounded repair and evidence integrity.

### Platform

Contracts, redaction, path validation, policy decisions, process
environment isolation, timeout and cancellation.

## Test evidence requirements

Every completed requirement should link to: - Test name/ID. - Command
and environment. - Result and timestamp. - Relevant logs/artifacts. -
Known limitations.

A passing test suite does not prove a feature is complete if critical
behavior is not covered.
