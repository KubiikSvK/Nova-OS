# Ecosystem Architecture & Ownership Boundaries

## 1. Canonical products and solutions

Plan A Revision 3 defines three independent pillars:

  -------------------------------------------------------------------------------------------------------
  Pillar            Physical root                   Canonical solution                  Ownership
  ----------------- ------------------------------- ----------------------------------- -----------------
  NØVA OS           `NovaOS/`                       `NovaOS.slnx`                       Builder, Welcome,
                                                                                        Control Center,
                                                                                        OS Shared
                                                                                        Contracts

  NØVA Development  `NOVA-Development-Autopilot/`   `NOVA-Development-Autopilot.slnx`   Autopilot
  Autopilot                                                                             capabilities

  NØVA Platform     `Platform/`                     `Platform/Nova.Platform.slnx`       Product-neutral
  Layer                                                                                 technical
                                                                                        libraries
  -------------------------------------------------------------------------------------------------------

Plan A Rev. 3 lists the OS solution's four projects as
`NovaOS.Shared.Contracts`, `NovaOS.Builder`, `NovaOS.Welcome`, and
`NovaOS.ControlCenter`. It lists the Autopilot structural-migration
solution scope as Storage and Storage.Tests; this is a migration
snapshot, not a complete statement of the eventual Autopilot product.

## 2. Dependency rules

``` text
NØVA OS ───────┐
               ├──> NØVA Platform Layer
Autopilot ─────┘

NØVA OS  -X-> Autopilot
Autopilot -X-> NØVA OS
Platform -X-> NØVA OS
Platform -X-> Autopilot
```

These are architectural constraints. Platform is downstream of products
and must remain product-neutral.

## 3. Platform module baseline from Plan A Rev. 3

-   `Nova.Platform.Contracts`
-   `Nova.Platform.Diagnostics`
-   `Nova.Platform.Security`
-   `Nova.Platform.Processes`
-   Tests: `Nova.Platform.Processes.Tests`,
    `Nova.Platform.Security.Tests`
-   Target framework: `net10.0`

Expected dependency direction: - Diagnostics → Contracts - Security →
Contracts - Processes → Contracts + Diagnostics - Processes must not
retain an unused Security project reference. - Autopilot Storage
references Platform Contracts directly through `ProjectReference`.

Do not add abstractions or cross-references merely to make the
architecture look more layered. A reference must have a concrete
consumer and clear ownership.

## 4. Shared Contracts vs Platform

**NØVA OS Shared Contracts** are product-level data contracts and
messages for the NØVA OS applications.\
**NØVA Platform Contracts** are technology-level primitives intended to
be reusable by multiple products.

Do not merge these projects by name similarity. Do not move
product-specific types into Platform.

## 5. Structural migration vs feature work

Plan A is structural migration. Plan B is feature implementation. They
are separate approvals and separate change scopes. Approval for one does
not authorize the other.

## 6. Architecture rules

-   Each product owns its business logic, UI, product workflows and
    product-specific persistence.
-   Platform owns reusable technical mechanisms, not product policy.
-   UI projects call application services; they do not directly own
    long-running process execution or system servicing logic.
-   External process execution must be centralized, constrained,
    observable and cancellable.
-   API and UI layers must not become alternative owners of business
    rules.
-   Cross-product integration must use versioned contracts and explicit
    compatibility rules.

## 7. Decisions still requiring validation

-   Confirm current physical paths and project references against the
    live repository before any migration.
-   Confirm whether the later Autopilot architecture includes desktop
    host, ASP.NET Core API and React dashboard as a subsequent product
    evolution. Do not conflate this with the earlier M1
    control-loop-only scope.
-   Define the exact NØVA OS ↔ Platform references only where a real
    need exists.
