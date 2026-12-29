# Requirements Traceability

## Purpose

Every important requirement must be traceable from user/product need
through design, implementation and verification.

## Required chain

`Product requirement → UX/architecture spec → component owner → implementation path → automated test → evidence → release note`

## Requirement ID convention

-   `ECO-*` ecosystem-wide.
-   `OS-*` NØVA OS.
-   `BLD-*` Builder.
-   `WEL-*` Welcome.
-   `CC-*` Control Center.
-   `CTR-*` Shared Contracts.
-   `AUTO-*` Autopilot.
-   `PLT-*` Platform.
-   `BRAND-*` brand/design.
-   `SEC-*` security.
-   `OPS-*` infrastructure/operations.

## Matrix template

  -----------------------------------------------------------------------------------------------------------------
  ID             Requirement     Owner       Spec section   Implementation   Test           Status       Evidence
  -------------- --------------- ----------- -------------- ---------------- -------------- ------------ ----------
  BLD-SRC-001    Inspect a       Builder     Builder §2     TBD              TBD            UNVERIFIED   TBD
                 supported                                                                               
                 Windows source                                                                          

  AUTO-RUN-001   Capture real    Autopilot   Autopilot §5   TBD              TBD            UNVERIFIED   TBD
                 agent                                                                                   
                 stdout/stderr                                                                           

  PLT-DEP-001    Platform has no Platform    Architecture   TBD              Architecture   TARGET       TBD
                 product                     §2                              test           DESIGN       
                 references                                                                              
  -----------------------------------------------------------------------------------------------------------------
