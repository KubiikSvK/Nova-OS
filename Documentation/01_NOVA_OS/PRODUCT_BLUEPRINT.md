# NØVA OS --- Product Blueprint

## Purpose

NØVA OS is the umbrella user-facing Windows product experience, composed
of Builder, Welcome and Control Center. It aims to make preparing,
installing and managing a Windows environment understandable,
configurable, branded and reproducible.

## Product boundaries

-   Builder handles pre-installation media and offline image work.
-   Welcome handles first-run and post-install work requiring a running
    system.
-   Control Center handles ongoing installed-system management.
-   Shared Contracts carries product-level shared types and messages.
-   Platform provides reusable technical mechanisms where justified.

## System profiles

The product reference describes three intended profiles: - **Gaming:**
reduce unnecessary background activity while preserving Windows, gaming
and driver functionality. - **Gaming & Streaming:** gaming-oriented
configuration while retaining OBS, audio, capture and recording
requirements. - **Everyday:** clean general-purpose environment with
privacy-conscious choices and broad compatibility.

Profiles are transparent starting points, not magical optimization
switches. Every applied change must be individually documented,
supportable and reversible where practical.

## User experience principles

-   One coherent brand and navigation language.
-   Explain consequences before applying system-level changes.
-   Show actual state and clear failure messages.
-   Do not represent unavailable functionality as complete.
-   Preserve security controls by default.
-   Keep the user in control of optional changes.
-   Localize all user-visible content.

## Lifecycle

``` mermaid
flowchart LR
  A[Prepare media: Builder] --> B[Install Windows]
  B --> C[First run: Welcome]
  C --> D[Manage system: Control Center]
  D --> E[Monitor configuration drift: future capability]
```

## Product-level acceptance

A release must demonstrate that: 1. Product responsibilities are not
duplicated across applications. 2. Branding and UX are consistent. 3.
The user's configuration and applied operations are accurately recorded.
4. Failure and recovery paths are understandable. 5. Localization,
accessibility and security are included in acceptance tests.
