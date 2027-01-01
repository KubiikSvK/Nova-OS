# NØVA Brand Guidelines

## 1. Brand concept

**Brand direction: Cosmic Graphite.** NØVA should feel premium, precise,
modern and technically capable. It must not become an exaggerated gaming
aesthetic.

### Core characteristics

-   Graphite Black foundations.
-   Cosmic Purple and restrained violet accents.
-   Subtle metallic silver details.
-   Layered surfaces and controlled depth.
-   Restrained glass-like effects.
-   Clear hierarchy and calm, readable interfaces.
-   Exo 2 as the established display/brand typeface direction.

Avoid aggressive RGB, visual clutter, skull motifs, generic cyberpunk
clichés, excessive glow and gratuitous animation.

## 2. Naming

-   Always write **NØVA OS™** with the Ø.
-   Use **NØVA Development Autopilot** for the developer automation
    product.
-   Use **NØVA Platform Layer** for the shared technical foundation.
-   Product names: Builder, Welcome, Control Center (CC).
-   Do not replace Ø with O in authored brand-facing documentation or
    artwork.

## 3. Color palette --- working tokens

The values below are a proposed implementation-ready starting point, not
verified existing source tokens. Preserve and refine existing repository
theme tokens where they already exist.

  Token                   Hex         Intended use
  ----------------------- ----------- -----------------------------
  `nova.graphite.950`     `#101014`   Main app background
  `nova.graphite.900`     `#17171E`   Primary surface
  `nova.graphite.800`     `#22222C`   Raised surface
  `nova.graphite.700`     `#30303C`   Borders / subtle separation
  `nova.purple.950`       `#21152F`   Deep cosmic panel
  `nova.purple.800`       `#4B2D70`   Secondary brand tone
  `nova.violet.500`       `#8B5CF6`   Primary accent
  `nova.violet.400`       `#A78BFA`   Hover / highlight
  `nova.silver.300`       `#C7C7D1`   Metallic detail
  `nova.text.primary`     `#F4F2F8`   Primary text
  `nova.text.secondary`   `#B8B5C2`   Secondary text
  `nova.status.success`   `#42B883`   Success
  `nova.status.warning`   `#E5A94D`   Warning
  `nova.status.error`     `#E16B75`   Error
  `nova.status.info`      `#67A8E8`   Information

Status colors are semantic and must not be replaced by violet. Maintain
WCAG contrast, especially for small text and controls.

## 4. Typography

-   Brand/display direction: Exo 2.
-   UI text: Exo 2 where legibility and rendering quality are
    acceptable; otherwise a system UI fallback is allowed.
-   Code/terminal: monospace font.
-   Define explicit type scale, line height, weight and truncation
    rules.
-   Bundle or reference fonts only after confirming license and
    redistribution rights.

## 5. Logo system

Required logo assets: - Primary wordmark. - Symbol/monogram. -
Horizontal and stacked lockups. - Light/dark monochrome variants. - App
icons and product family marks. - Clear-space and minimum-size rules. -
Incorrect-use examples.

The supplied `assets/brand/nova-wordmark.svg` and `nova-symbol.svg` are
starter vector concepts, not final approved trademarks. Replace only
after brand-owner approval.

## 6. Product differentiation

All products share the same foundation, typography and interaction
language. Product differentiation should use iconography, accent
composition and information architecture --- not unrelated palettes. -
Builder: guided, reassuring, task-oriented. - Welcome: warm, clear,
low-friction. - Control Center: information-dense but calm and
controllable. - Autopilot: operational, precise, high-information
developer workspace. - Platform: technical identity for documentation
and diagnostics, not a consumer-facing app brand.

## 7. Imagery and illustration

Prefer abstract cosmic geometry, subtle gradients, precise linework and
restrained depth. Product screenshots must show real implemented UI or
be clearly marked as conceptual mockups. Do not use decorative imagery
that obscures controls or status.

## 8. Brand governance

Any change to logo, primary palette, typography or naming requires a
recorded decision. Product teams may add semantic tokens but may not
independently redefine the core brand.
