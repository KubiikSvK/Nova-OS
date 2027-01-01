# NØVA Design System

## 1. Design goals

Consistency, clarity, accessibility, low cognitive load, honest status
and recognizable Cosmic Graphite identity.

## 2. Foundations

-   Color: semantic tokens from Brand Guidelines.
-   Typography: Exo 2 brand/UI direction with system fallback; monospace
    for code.
-   Spacing: 4 px base unit; common scale 4, 8, 12, 16, 24, 32, 48, 64.
-   Radius: 6 px compact controls, 10 px cards, 14 px dialogs; use
    consistently.
-   Elevation: layered graphite surfaces and subtle borders before
    shadows.
-   Motion: short, purposeful transitions; respect reduced-motion
    settings.

## 3. Component specification template

Every reusable component must document: 1. Purpose and when to use it.
2. Anatomy and layout. 3. Variants and sizes. 4. States: default, hover,
focus, pressed, disabled, loading, success, warning, error. 5. Keyboard
behavior and accessibility name. 6. Responsive behavior. 7. Localization
and long-text behavior. 8. Design tokens used. 9. Implementation
component/API. 10. Automated visual/behavior tests.

## 4. Core component inventory

-   App shell, navigation rail/sidebar, top bar, page header.
-   Buttons: primary, secondary, subtle, destructive.
-   Inputs: text, search, select, checkbox, radio, toggle, slider.
-   Cards, panels, section headers, badges and status indicators.
-   Dialogs, sheets, popovers, tooltips and confirmation prompts.
-   Progress bars, stepper, skeletons and empty states.
-   Data tables, filters and pagination.
-   Timeline, event log and terminal output.
-   Toasts and inline validation messages.

## 5. Interaction rules

-   Never rely on color alone to communicate status.
-   Destructive actions require explicit, contextual confirmation.
-   Show progress only when it reflects real work.
-   Distinguish indeterminate from determinate progress.
-   Preserve keyboard focus and provide visible focus rings.
-   Avoid surprise navigation and modal stacking.
-   Do not animate data changes in ways that impair reading.
-   Respect Windows reduced-motion and high-contrast settings where
    possible.

## 6. Accessibility baseline

Target WCAG 2.2 AA for web UI and equivalent platform accessibility
practices for WinUI: - Text contrast at least 4.5:1 for normal text and
3:1 for large text. - Keyboard access to all interactive controls. -
Visible focus. - Accessible names and roles. - Screen-reader
announcements for asynchronous state changes. - Scalable text and
localization expansion. - No meaning conveyed solely by color, shape or
motion.

## 7. Platform mapping

-   WinUI 3: use native controls and Fluent behavior where it improves
    consistency and accessibility; apply NØVA tokens through shared
    resources.
-   React dashboard: implement tokens as CSS variables/design tokens and
    use a consistent component library. shadcn/ui/Tailwind are target
    choices subject to repository confirmation.
-   Keep interaction semantics aligned even if the native control
    appearance differs by platform.

## 8. Design-to-code governance

A visual spec is not complete until each production component maps to a
code owner and test. Do not maintain a mockup-only component catalog
that diverges from shipped UI.
