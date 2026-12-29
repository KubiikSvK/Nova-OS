# NØVA Ecosystem Blueprint

**Product, Architecture, Engineering & Brand Reference**\
**Version:** 1.0 · **Baseline date:** 27 December 2026\
**Status:** Consolidated reference package --- source-grounded, with
explicit target designs and open decisions.

> This package is intended to replace the *working documentation
> structure* with one coherent, product-oriented documentation library.
> It does not authorize deleting original vision archives, historical
> decisions, source specifications, implementation reports, or user
> data.

## Start here

1.  `00_ECOSYSTEM/ECOSYSTEM_OVERVIEW.md` --- what NØVA is and how the
    products relate.
2.  `00_ECOSYSTEM/ARCHITECTURE_AND_BOUNDARIES.md` --- ownership,
    dependency rules and solution boundaries.
3.  `00_ECOSYSTEM/REBUILD_DIRECTION_AND_DECISIONS.md` --- rebuild
    motivation, principles to preserve, technology/repository proposals
    and decisions still open (28 December 2026).
4.  `07_BRAND_DESIGN/BRAND_GUIDELINES.md` --- visual identity and
    product branding.
5.  Open the relevant product folder for implementation details.
6.  `11_ENGINEERING_GOVERNANCE/IMPLEMENTATION_STATUS.md` --- how to
    distinguish implemented, partial and planned work.

## Documentation map

  -----------------------------------------------------------------------
  Area                                Purpose
  ----------------------------------- -----------------------------------
  `00_ECOSYSTEM`                      Whole ecosystem, principles,
                                      architecture, glossary

  `01_NOVA_OS`                        NØVA OS product as a whole

  `02_BUILDER`                        Windows source, customization and
                                      installation-media creation

  `03_WELCOME`                        First-run and post-install
                                      onboarding

  `04_CONTROL_CENTER`                 Installed-system management

  `05_SHARED_CONTRACTS`               NØVA OS-owned shared application
                                      contracts

  `06_AUTOPILOT`                      Autonomous development system

  `07_BRAND_DESIGN`                   Brand, visual system, UX and screen
                                      specifications

  `08_PLATFORM`                       Independent shared technical
                                      foundation

  `09_INFRASTRUCTURE`                 Build, release, deployment and
                                      operations

  `10_SECURITY_QUALITY`               Security model, quality and
                                      verification

  `11_ENGINEERING_GOVERNANCE`         Contribution rules, ADRs,
                                      traceability, status

  `12_ROADMAP`                        Product evolution and dependencies

  `assets`                            Brand source assets and design
                                      tokens
  -----------------------------------------------------------------------

## Evidence labels

-   **IMPLEMENTED** --- verified implementation evidence exists for the
    stated scope.
-   **PARTIAL** --- implementation exists but does not satisfy the full
    requirement.
-   **TARGET DESIGN** --- intended architecture or behavior; not a claim
    of implementation.
-   **PLANNED** --- accepted direction awaiting implementation.
-   **DECISION REQUIRED** --- product owner decision is needed.
-   **UNVERIFIED** --- source material does not establish current state.

The status of a feature must never be inferred from its appearance in
this blueprint.

## Important source and scope note

This blueprint consolidates the available product references, Builder
reference, Plan A Revision 3, and the AUTO-CORE-002
implementation-context extract. The original complete `00_VISION`
baseline archive was not available among the inspectable source
materials for this package. Therefore, this is a substantial working
replacement blueprint, **not a certified verbatim migration of every
original vision decision**. Original vision/history materials must be
retained and reconciled before they are retired.

## Canonical architecture decisions captured here

-   NØVA OS and NØVA Development Autopilot are independent products.
-   NØVA Platform Layer is a separate, product-neutral foundation.
-   Products may depend on Platform; Platform must not depend on either
    product.
-   NØVA OS must not depend on Autopilot.
-   `NovaOS.slnx`, `NOVA-Development-Autopilot.slnx`, and
    `Platform/Nova.Platform.slnx` are separate solution boundaries in
    Plan A Rev. 3.
-   Plan A structural migration and Plan B feature implementation
    require separate approvals.
-   No commit, push, destructive cleanup, publication, or user-data
    deletion is authorized by this documentation.

## Rebuild discussion — 28 December 2026

The current rebuild direction and its unresolved choices are recorded in
`00_ECOSYSTEM/REBUILD_DIRECTION_AND_DECISIONS.md`. The Builder's preferred
implementation sequence—runnable desktop shell first, then real capabilities
integrated page by page—is also recorded there and in
`02_BUILDER/BUILDER_SPECIFICATION.md`. This is a working decision record,
not a replacement for the detailed product specifications. Rust for Builder/Control Center, C#/.NET for Welcome,
PowerShell for Windows provisioning, and separate repositories were
discussed as options; none is declared canonical until explicitly
approved.

## Replacement procedure

1.  Back up the current documentation tree and preserve the original
    vision archive.
2.  Review this package against the original vision baseline when
    available.
3.  Copy the package's numbered folders and `assets` into the
    repository's chosen documentation root.
4.  Update repository-level links and agent instructions to point to
    this `README.md`.
5.  Keep original source specifications and historical records in a
    clearly marked `08_HISTORY` or `source-archive` area; do not
    silently discard them.
6.  Reconcile `UNVERIFIED` and `DECISION REQUIRED` entries with the
    actual repository and product owner.
7.  Only then remove obsolete duplicate *working* docs, after confirming
    no links or required history depend on them.

This package does not prescribe deleting source code, project folders,
Graphify data, build artifacts, or repository files.
