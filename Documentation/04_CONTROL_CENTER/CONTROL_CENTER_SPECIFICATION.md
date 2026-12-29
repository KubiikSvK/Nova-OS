# NØVA OS Control Center --- Product & Technical Specification

## Mission

Control Center (CC) is the ongoing management application for an already
installed Windows environment. It owns user-facing management workflows,
not Builder's offline servicing pipeline.

## Intended capability areas

-   Application catalog, installation and update monitoring.
-   Driver status and supported driver update workflows.
-   Gaming, streaming and everyday profiles.
-   Supported system configuration and privacy options.
-   Theme and personalization management.
-   System diagnostics and health overview.
-   Restore defaults and configuration recovery.
-   Configuration history and transparency.

These are product directions from the available references. Each
capability must be verified against current implementation before being
labeled implemented.

## Design rules

-   Clearly distinguish recommended, optional, applied, pending,
    unsupported and failed states.
-   Show the source and impact of a setting.
-   Offer restore/default behavior where technically safe.
-   Do not claim performance gains without reproducible measurements.
-   Do not casually disable Defender, Firewall, Windows Update or
    essential services.
-   Avoid registry changes without documented ownership, compatibility
    and rollback.
-   Never bundle untrusted software sources.

## Architecture

-   WinUI 3 / .NET 10 baseline, subject to repository verification.
-   MVVM; services own system operations.
-   Shared system information should not be reimplemented independently
    in every page.
-   Package/update providers should be isolated behind interfaces.
-   Long-running operations must support cancellation, progress and
    recovery.
-   Store configuration and operation history in a versioned format.

## Main navigation --- proposed

Overview · Applications · Drivers · Profiles · System · Personalization
· Diagnostics · Settings.

This is a target navigation proposal, not proof of existing screens.

## Acceptance criteria

-   Every displayed status comes from a real provider or is marked
    unavailable.
-   Each change describes its effect and risk.
-   Operations are logged with timestamp, outcome and relevant
    version/source.
-   Rollback is offered only where it is genuinely supported.
-   Provider failures do not leave the UI in a false success state.
