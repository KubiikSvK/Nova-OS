# GPU & Graphics Optimization

## Executive recommendation

GPU optimization must be vendor-aware and mostly per-game. Preserve driver defaults unless the game, GPU, monitor and workload justify a documented feature. NØVA must not apply one global NVIDIA/AMD/Intel profile to every game.

## Catalog

| ID | Setting | Recommendation | Evidence | Notes |
|---|---|---|---|---|
| GPU-001 | Official GPU driver | `KEEP` / user-approved update | `DOCUMENTED` | Use official vendor/OEM channels. Avoid forced driver replacement during active use. |
| GPU-002 | Hardware-Accelerated GPU Scheduling (HAGS) | `OPTIONAL_RUNTIME` | `BENCHMARK_REQUIRED` | Capability and driver dependent. Test on/off per supported GPU/driver; do not claim universal FPS gain. |
| GPU-003 | Windows per-app GPU preference | `PER_GAME` | `DOCUMENTED` | On hybrid graphics systems, select High performance GPU only for the intended game when required. |
| GPU-004 | NVIDIA Power Management Mode | `PER_GAME` | `DOCUMENTED` | Driver default is appropriate globally. Prefer maximum performance only for a diagnosed per-game clock/latency issue and measure power/thermals. |
| GPU-005 | NVIDIA Low Latency Mode | `PER_GAME` | `DOCUMENTED` | Use only where appropriate; if game supports NVIDIA Reflex, prefer Reflex. |
| GPU-006 | NVIDIA Reflex | `PER_GAME` | `DOCUMENTED` | Enable in supported games when desired; game integration controls render queue synchronization. |
| GPU-007 | NVIDIA Shader Cache | `KEEP` | `DOCUMENTED` | Keep enabled/driver managed. Do not clear cache as routine “optimization”; shader rebuild can cause stutter. |
| GPU-008 | NVIDIA Shader Cache Size | `KEEP` / optional disk management | `DOCUMENTED` | Choose sufficient cache capacity; unlimited is not inherently faster. |
| GPU-009 | G-SYNC / VRR | `OPTIONAL_RUNTIME` | `DOCUMENTED` | Configure only with compatible display and user preference. Coordinate with in-game V-Sync/frame cap. |
| GPU-010 | NVIDIA V-Sync / driver V-Sync | `PER_GAME` | `BENCHMARK_REQUIRED` | Avoid universal overrides; display pipeline and VRR setup matter. |
| GPU-011 | AMD Radeon Anti-Lag | `PER_GAME` | `DOCUMENTED` | Supported Radeon GPUs; latency feature, not a general FPS booster. |
| GPU-012 | AMD Radeon Anti-Lag 2 | `PER_GAME` | `DOCUMENTED` | Requires game integration and supported GPU; never force through global registry. |
| GPU-013 | AMD Radeon Chill | `PER_GAME` | `DOCUMENTED` | Frame-rate/power control; not a raw performance boost. |
| GPU-014 | AMD Radeon Boost | `PER_GAME` | `DOCUMENTED` | Dynamic resolution behavior; image-quality trade-off and supported titles only. |
| GPU-015 | AMD HYPR-RX | `PER_GAME` / user choice | `DOCUMENTED` | Bundles features; explain each effect and potential trade-offs. |
| GPU-016 | Resizable BAR / Smart Access Memory | `HARDWARE_SPECIFIC` | `DOCUMENTED` | Requires supported CPU, motherboard, firmware, GPU and driver; BIOS setting is user/OEM controlled. |
| GPU-017 | Intel Arc ReBAR | `HARDWARE_SPECIFIC` | `DOCUMENTED` | Check official platform requirements; do not change firmware automatically. |
| GPU-018 | GPU overclock / undervolt | `DO_NOT_APPLY` automatically | `RISKY` | Stability, warranty, thermals and vendor tool dependencies. User-only advanced operation. |
| GPU-019 | MPO / Multiplane Overlay registry hacks | `DO_NOT_APPLY` | `NO_GENERAL_BENEFIT` | Troubleshooting-only when a reproducible display issue is diagnosed. |
| GPU-020 | TDR timeout registry changes | `DO_NOT_APPLY` | `RISKY` | Do not mask GPU hangs by increasing timeout. |
| GPU-021 | Global texture filtering / quality overrides | `DO_NOT_APPLY` | `NO_GENERAL_BENEFIT` | Per-game graphics decisions belong to user/game. |
| GPU-022 | Background GPU app control | `OPTIONAL_RUNTIME` | `MECHANISM_KNOWN` | User-visible per-app controls; do not kill overlays, capture, audio or accessibility apps blindly. |

## NVIDIA-specific guidance

- Prefer game-integrated NVIDIA Reflex when supported. NVIDIA states Reflex is more effective than driver Ultra Low Latency Mode and overrides its functionality when both are enabled.
- If Reflex is unavailable, test driver Low Latency Mode per game. Its queue behavior can trade throughput for latency.
- Keep shader cache enabled; cache helps avoid repeated shader compilation. Driver updates may invalidate it, so first-run stutter after an update is not necessarily a system regression.
- Use Prefer Maximum Performance only as a per-game exception, not global default.
- Keep driver-managed power behavior as the baseline.

## AMD-specific guidance

- Radeon Anti-Lag and Anti-Lag 2 are latency technologies; Anti-Lag 2 requires game integration and supported hardware.
- Radeon Chill is a frame-rate/power feature; do not label it an FPS boost.
- Radeon Boost trades dynamic resolution for performance in supported titles.
- HYPR-RX is a convenience profile, not a universal NØVA default. Explain which subfeatures it enables.
- SAM/Resizable BAR is a platform capability, not a Windows registry tweak.

## Intel-specific guidance

- Detect Intel Arc and integrated graphics separately.
- Check official driver/platform requirements for Resizable BAR.
- Do not apply NVIDIA/AMD settings to Intel devices.
- Use per-app GPU selection on hybrid systems when supported by Windows and OEM graphics switching.

## HAGS and Windows graphics settings

HAGS must be tested on the actual GPU/driver/game matrix. Keep the Windows default if no repeatable benefit is observed. Do not automatically toggle HAGS as a blanket gaming tweak.

Windows “Optimizations for windowed games” applies to supported DirectX 10/11 windowed and borderless games and transitions eligible presentation to the flip model. It should generally remain enabled where supported, but allow per-game opt-out for compatibility issues.

## Rejected GPU tweaks

- Global “maximum performance” for every application.
- Force all games to Low Latency Ultra regardless of Reflex.
- Disable shader cache or clear it periodically.
- Force MPO off without a diagnosed issue.
- Increase TDR delay to hide instability.
- Disable GPU power management globally.
- Force ReBAR via unsupported registry modifications.
- Apply GPU overclock/undervolt automatically.

## Sources

See [SOURCES.md](SOURCES.md) for NVIDIA Control Panel, NVIDIA Reflex, AMD Anti-Lag and Microsoft graphics references.
