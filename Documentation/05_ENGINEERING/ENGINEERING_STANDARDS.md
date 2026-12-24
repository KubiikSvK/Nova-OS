# Engineering standards

1. Inspect the existing implementation before designing a change.
2. Identify affected projects, dependencies, compatibility and security risks.
3. Keep changes focused and avoid unnecessary abstractions/dependencies.
4. Preserve established UX, localization and design tokens unless a redesign is explicitly approved.
5. Add or update tests for changed behavior and edge cases.
6. Verify cancellation, async behavior, filesystem boundaries and process execution.
7. Run restore/build/test for affected projects; report exact commands and results.
8. Never claim tests passed without running them.
9. Review the complete diff independently.
10. Update canonical documentation only through an authorized maintainer workflow; AI findings go to `WORK/`.

The original workflow is preserved in `DEVELOPMENT_WORKFLOW_BASELINE.md` for traceability. Some links and referenced specifications in that file may point to paths outside this revised package and must be reconciled during repository integration.
