---
name: nova-gpui-development
description: NØVA OS-specific Rust and GPUI development. Use when building desktop UI, views, components, rendering, application state, interactions, Windows integration, or GPUI tests.
---

# NØVA OS — GPUI Development

## Technology direction

- Use Rust as the primary implementation language.
- Use GPUI as the desktop UI framework.
- Do not introduce WinUI 3, WPF, MAUI or another UI framework.
- Do not create parallel UI prototypes.
- Builder and Control Center are separate applications.
- Share reusable Rust crates and NØVA Design System components.
- Keep application/domain logic independent from GPUI wherever practical.

## GPUI fundamentals

- Use GPUI's Application, Window, Entity, Context, Render and Element APIs.
- Understand ownership and entity lifetimes before introducing shared state.
- Use cx.notify() when entity state changes require a redraw.
- Use typed Actions and key bindings for user interactions.
- Use GPUI focus, event propagation and input systems instead of ad-hoc global handlers.
- Use GPUI executors for asynchronous work.
- Never block the UI thread with filesystem, network, process or lengthy computation.
- Use cancellation and progress reporting for long-running operations.
- Prefer reusable components over duplicated view implementations.

## API and dependency discipline

- GPUI is pre-1.0. Its API can change.
- Check the actual Cargo.lock, Cargo.toml and installed GPUI API before implementation.
- Consult current official GPUI documentation and upstream examples.
- Never invent GPUI methods, traits or APIs.
- Keep gpui and gpui_platform versions compatible and upgrade them together.
- Do not blindly copy implementation details from the Zed editor.
- Prefer the repository's pinned dependency versions over arbitrary latest versions.
- Explain breaking API changes before changing dependency versions.

## NØVA Design System

Build a shared design system for Builder and Control Center.

It must cover:
- Design tokens: colors, typography, spacing, radii, borders and shadows.
- Reusable controls and layout primitives.
- Interaction states: hover, pressed, focused, disabled and loading.
- Consistent navigation, dialogs, menus, tooltips and notifications.
- Animation and transition conventions.
- Lucide icon integration.
- Dark visual identity: Graphite Black, Deep Cosmic Purple, Violet Accent and Silver.
- Windows 11 Mica integration where supported and appropriate.

Do not hardcode design tokens independently in individual applications.

## Windows platform integration

- Target Windows desktop as the primary platform.
- Use GPUI's supported Windows platform and rendering backend first.
- Keep platform-specific code behind narrow Rust abstractions.
- Use Win32, DirectWrite or Direct3D APIs only when GPUI does not provide the required capability.
- Do not build a parallel rendering engine.
- Keep Windows provisioning and deep system configuration in PowerShell where appropriate.
- Avoid unnecessary third-party system utilities.

## Application architecture

- Separate UI, application services, domain logic and platform infrastructure.
- Keep shared functionality in reusable crates.
- Do not couple Builder to Control Center internals.
- Prefer explicit interfaces and clear ownership boundaries.
- Keep long-running operations asynchronous.
- Report errors explicitly; never fake successful operations.
- Preserve extensibility without introducing speculative abstractions.

## Testing

- Test domain and service logic independently of the UI.
- Use GPUI's test facilities when supported by the pinned version.
- Test keyboard interaction, focus, state transitions and user-visible behavior.
- Add regression tests for fixed defects.
- Run cargo fmt --check, relevant cargo test and cargo clippy checks.
- Never claim a test passed unless it was executed.
- Keep benchmarks representative of production behavior.

## Performance

- Avoid unnecessary allocations and repeated expensive work in render paths.
- Keep rendering responsive during background operations.
- Use virtualization for large lists.
- Measure before optimizing.
- Never trade correctness or responsiveness for synthetic benchmark improvements.

## Agent behavior

- Read existing architecture and Graphify information before modifying code.
- Delegate independent tasks to specialized agents.
- Assign explicit file ownership and acceptance criteria.
- Avoid concurrent edits to the same files.
- Integrate and test all agent contributions.
- Do not perform repetitive full audits during ordinary implementation.
- Perform comprehensive audits at project milestones.

## Git safety

- Never commit or push without explicit user authorization.
- Never rewrite history without explicit authorization.
- Never discard user changes.
- Preserve existing documentation and GitHub Pages configuration.
