# Architecture principles

**Status: governing baseline distilled from the supplied engineering and project docs; validate against current source.**

1. **MVVM for WinUI presentation.** Views should remain thin; state and behavior belong in ViewModels/application services where practical.
2. **Dependency injection.** Service lifetime and ownership must be explicit and consistent.
3. **Separation of concerns.** UI must not own persistence, process execution, Windows servicing, or security policy.
4. **Shared contracts stay small.** Promote a type to shared contracts only when multiple products genuinely consume it.
5. **Versioned persistence.** Persisted JSON has an explicit schema version, safe fallback/migration behavior, and atomic writes where required.
6. **Honest state.** Empty, unavailable, placeholder, failed and not-configured states must not be presented as completed functionality.
7. **Asynchronous operations.** Long-running IO, process and image operations must not block the UI; cancellation and cleanup behavior must be explicit.
8. **Observable failures.** Avoid empty catch blocks and silent failure. Use structured diagnostics and user-appropriate error surfaces.
9. **Security by boundary.** Validate paths and inputs, constrain process execution, protect secrets, and preserve Windows security features.
10. **Evidence-based docs.** Architecture diagrams and dependency statements must match project references and actual code.

## Dependency direction

The supplied archive does not contain a complete current dependency map. Do not publish a definitive graph until all `.slnx`, `.csproj`, project references, DI registrations and runtime integrations have been inspected.
