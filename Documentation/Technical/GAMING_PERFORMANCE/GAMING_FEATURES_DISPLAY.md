# Windows Gaming Features, Display & Presentation

## Executive recommendation

Keep native Windows gaming support enabled. Expose capture/recording as user choices because background recording can consume CPU, GPU, memory and storage bandwidth. Preserve Game Mode and supported windowed-game optimizations unless a title-specific compatibility issue is found.

## Catalog

| ID | Feature | Recommendation | Evidence | Notes |
|---|---|---|---|---|
| GAME-001 | Windows Game Mode | `ENABLE_DEFAULT` | `DOCUMENTED` | Keep enabled as Windows gaming feature; do not promise a fixed FPS gain. |
| GAME-002 | Xbox Game Bar | `KEEP` / user choice | `DOCUMENTED` | Keep components for supported capture, overlay and Xbox integration. |
| GAME-003 | Background capture / Game DVR | `OPTIONAL_RUNTIME` | `MECHANISM_KNOWN` | Disable background recording only if user does not use it; preserve manual capture if desired. |
| GAME-004 | Game Bar capture quality | `OPTIONAL_RUNTIME` | `MECHANISM_KNOWN` | User-controlled quality, frame rate, audio and storage destination. |
| GAME-005 | Optimizations for windowed games | `ENABLE_DEFAULT` where supported | `DOCUMENTED` | Supports compatible DX10/DX11 windowed/borderless games; allow per-game opt-out. |
| GAME-006 | Fullscreen optimizations | `KEEP` | `MECHANISM_KNOWN` | Do not force-disable globally; compatibility is title-specific. |
| GAME-007 | Variable Refresh Rate | `OPTIONAL_RUNTIME` | `DOCUMENTED` | Enable only with supported display/GPU and user preference. |
| GAME-008 | Auto HDR | `OPTIONAL_RUNTIME` | `DOCUMENTED` | Requires HDR display; image preference, not raw FPS optimization. |
| GAME-009 | HDR calibration | `OPTIONAL_RUNTIME` | `MECHANISM_KNOWN` | User/display-specific calibration. |
| GAME-010 | Refresh rate selection | `ENABLE_DEFAULT` / user choice | `DOCUMENTED` | Ensure monitor is configured at its intended supported refresh rate. |
| GAME-011 | V-Sync / frame caps | `PER_GAME` | `BENCHMARK_REQUIRED` | Coordinate with VRR, display refresh and latency target. |
| GAME-012 | Overlays (Steam, Discord, GPU vendor) | `OPTIONAL_RUNTIME` | `BENCHMARK_REQUIRED` | Do not disable automatically; allow diagnosis of overlay conflicts/performance issues. |
| GAME-013 | Hardware capture / encoder selection | `PER_GAME` | `HARDWARE_SPECIFIC` | Prefer supported hardware encoding for streaming/recording where quality and compatibility are acceptable. |
| GAME-014 | Xbox / GameInput dependencies | `PROTECTED` | `DOCUMENTED` | Preserve required services/components; do not debloat gaming infrastructure. |

## Recommended behavior

- Keep Game Mode enabled unless testing identifies a title-specific issue.
- Do not remove Game Bar or Xbox components from the universal baseline.
- Offer a simple capture switch: “Background recording on/off”. Explain that it affects capture availability and can change resource use.
- Do not turn off manual screenshots/recording just because background capture is disabled.
- Detect the active display refresh rate and expose a reminder if a high-refresh monitor is running at a lower mode.
- Do not force V-Sync, frame limit or VRR values globally. Provide per-game guidance only.
- Preserve Windows display features and accessibility features.

## Streaming-specific note

A streaming profile must not blindly disable overlays, Game Bar or capture features. It must preserve the user's selected OBS/encoder/audio/capture stack and measure combined game + encode + network performance.

## Sources

See [SOURCES.md](SOURCES.md), especially Microsoft Windows gaming, windowed-game optimization and display feature documentation.
