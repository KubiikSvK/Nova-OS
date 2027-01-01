# Implementation Status & Evidence Rules

## Why this exists

The documentation describes both existing work and target capabilities.
Without explicit labels, a future developer may mistake an aspiration
for a shipped feature.

## Required status labels

-   **IMPLEMENTED:** code exists and verification evidence confirms the
    behavior.
-   **PARTIAL:** some code or workflow exists, but requirements remain
    unmet.
-   **PLANNED:** accepted direction, not yet implemented.
-   **TARGET DESIGN:** desired end-state architecture/behavior.
-   **UNVERIFIED:** current repository state has not been inspected.
-   **DECISION REQUIRED:** owner input is required.

## Evidence record template

  Field            Required value
  ---------------- -------------------------
  Requirement ID   Stable ID
  Product/module   Owning product
  Status           One label above
  Implementation   Project/path/symbol
  Verification     Test/command
  Evidence         Log, report or artifact
  Known gap        Remaining limitation
  Last verified    Date and revision

## Baseline cautions

-   Plan A Rev. 3 is a specification and explicitly says no
    migration/implementation had been performed at the time it was
    authored.
-   AUTO-CORE-002 context describes required work and inspected
    components; it is not itself proof that every requirement passed.
-   Older README status statements may be stale.
-   Always inspect current code and tests before upgrading status to
    IMPLEMENTED.
