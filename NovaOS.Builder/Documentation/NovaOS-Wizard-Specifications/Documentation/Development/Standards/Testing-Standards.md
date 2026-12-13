# Nova OS – Testing Standards

Tests verify behavior, not merely implementation details.

Prefer deterministic tests: no live Microsoft endpoints in unit tests, no real-network-speed assumptions, avoid arbitrary sleeps, use controlled fakes/mocks and temporary directories with cleanup.

Wizard test categories:
- Happy path and validation failures.
- Forward/back navigation.
- State persistence and restore.
- Cancellation and failure recovery.
- Stale-state invalidation.
- Duplicate invocation/reentrancy where applicable.
- Localization resource completeness.
- Serialization compatibility.

Verify actual state and filesystem effects, including absence of unintended side effects. Report exact test names, counts, failures and commands. A compiling test project is not evidence of coverage.
