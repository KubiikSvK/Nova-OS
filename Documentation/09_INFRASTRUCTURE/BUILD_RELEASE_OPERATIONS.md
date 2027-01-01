# Build, Release & Operations

## Solution boundaries

-   NØVA OS: `NovaOS.slnx`.
-   NØVA Development Autopilot: `NOVA-Development-Autopilot.slnx`.
-   NØVA Platform: `Platform/Nova.Platform.slnx`.

These names and locations come from Plan A Rev. 3 and must be checked
against the current repository before running commands.

## Build principles

-   Build each canonical solution independently in Release.
-   Pin SDK/runtime and document prerequisites.
-   Restore must be deterministic and should not silently change package
    versions.
-   Record warnings separately from errors.
-   Treat new warnings as investigation items.
-   Do not update dependencies solely to silence warnings during
    unrelated structural work.

## CI expectations

-   Restore, build, unit tests, integration tests and architecture
    tests.
-   Publish test results and logs as artifacts.
-   Verify project references and dependency direction.
-   Verify formatting/analyzers where configured.
-   Use least-privilege CI credentials.
-   Protect release and publishing workflows.

## Release engineering

-   Version products independently unless a coordinated release is
    intentionally defined.
-   Generate release notes from verified changes.
-   Sign binaries and installers where required.
-   Publish checksums and provenance.
-   Preserve rollback packages and prior supported versions.
-   Never publish from an agent run without explicit authorization.

## Operations

Document logs, diagnostics, support bundles, configuration locations,
upgrade paths, backup/restore and uninstall behavior for each product.
