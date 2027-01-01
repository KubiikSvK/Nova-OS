# NØVA Platform Layer --- Specification

## Mission

Platform is a product-neutral shared technical foundation. It is owned
by neither NØVA OS nor Autopilot. Both may consume it; it must never
depend on either product.

## Initial module boundaries from Plan A Rev. 3

### Nova.Platform.Contracts

Pure shared primitives and contracts. No product-specific types and no
dependency on other Platform modules.

### Nova.Platform.Diagnostics

Logging, structured log events, redaction, in-memory logger and
health-check abstractions/aggregation. Depends on Contracts.

### Nova.Platform.Security

Path validation, policy abstractions, secret-store abstraction and
low-level security primitives. Depends on Contracts.

### Nova.Platform.Processes

Constrained process execution primitives. Depends on Contracts and
Diagnostics. Do not retain unused references.

## Target framework

`net10.0` per Plan A Rev. 3.

## Design rules

-   Small, focused libraries.
-   No UI dependencies.
-   No product business logic.
-   No direct provider integrations unless genuinely generic and
    approved.
-   No dependency on NØVA OS or Autopilot.
-   Public APIs should be minimal, documented and tested.
-   Security behavior must fail closed where appropriate.
-   Secrets must be redacted from diagnostics.
-   Process execution must have explicit environment, working directory,
    timeout and cancellation policies.

## Adoption and package policy

Do not split every shared helper into a package prematurely. Extract or
publish reusable packages only when APIs are stable and at least one
real consumer demonstrates the need. Existing `NovaOS.Shared.Contracts`
must not be replaced or merged by assumption.

## Acceptance

-   Dependency graph is acyclic and matches ownership.
-   All public contracts have tests and XML/API documentation where
    appropriate.
-   Security and process behavior is tested against failure and
    adversarial input.
-   No product-specific references exist.
