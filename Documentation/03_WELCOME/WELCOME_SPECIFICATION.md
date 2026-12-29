# NØVA OS Welcome --- Product & Technical Specification

## Mission

Welcome is the first-run experience after Windows installation. It
completes tasks that require a running Windows system, an active user
session, installed services or interactive consent. It must not
duplicate Builder's offline image pipeline.

## Intended user journey

1.  Detect first-run context and read a supported, versioned NØVA
    configuration manifest if present.
2.  Explain which setup steps are available and why.
3.  Present recommended applications, drivers or configuration choices.
4.  Let the user review and consent to optional operations.
5.  Execute supported tasks with progress, cancellation and clear
    failure states.
6.  Record what completed, what was skipped and what failed.
7.  Hand the user into the normal Windows experience and Control Center.

## Functional areas --- target design

-   Welcome/onboarding shell.
-   System and hardware detection through reusable services.
-   Driver recommendation and installation hand-off (no unverified
    driver packages).
-   Optional application selection and installation.
-   Privacy and preference setup.
-   Theme/personalization hand-off.
-   Setup checklist and recovery.
-   Localization and accessibility.

## Technical principles

-   Do not run elevated operations unless required.
-   Separate detection, recommendation and execution.
-   Never silently install optional software.
-   Verify publisher/source and package integrity.
-   Use explicit operation states and resumable progress where safe.
-   Do not assume the Builder's host hardware equals the installed
    target.
-   Keep all user-visible strings localized.

## UX requirements

The interface should feel welcoming and calm, not like a technical
control panel. Explain each choice in plain language. Provide
"recommended" defaults without hiding advanced controls.

## Integration

Welcome may consume a versioned configuration manifest produced by
Builder. The schema, signature/trust model, migration policy and
compatibility rules are **DECISION REQUIRED**.

## Acceptance criteria

-   First-run state is detected reliably.
-   User can skip optional steps.
-   No operation is reported as successful without verification.
-   Failed tasks can be retried safely.
-   User choices persist.
-   Installed applications and drivers have provenance and version
    records.
