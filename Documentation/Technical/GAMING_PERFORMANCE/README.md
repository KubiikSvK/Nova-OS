# NØVA OS — Gaming Performance & Hardware Optimization

**Document set:** `NOVA-GAMEPERF-001`  
**Status:** Research-backed product/engineering specification; not implementation authorization  
**Target OS:** Windows 11 Pro (standard, non-N)  
**Prepared:** 2026-12-18  
**Repository target:** `KubiikSvK/Nova-OS`  
**Required branch:** `worktree-enable-windows-targeting`  
**Branch baseline reviewed:** `a529ceac3de170c778f691716a6bf4afe79d32e5`

## 1. Purpose

This document set defines a complete, research-backed catalog for Windows gaming performance and hardware-aware optimization in NØVA OS. It is intended to be handed to Claude Code or used as the specification foundation for a future NØVA Autopilot.

It is a product and engineering specification, not an implementation. No registry values, services, policies, drivers, power plans or runtime settings are changed by this document.

## 2. Architectural boundary — mandatory

NØVA OS produces **one universal, profile-neutral Windows 11 Pro ISO**.

- **Builder / ISO:** only approved, hardware-independent offline baseline changes. No Gaming/Streaming/Everyday selection and no hardware-specific performance tuning.
- **Welcome Engine:** first-run hardware and capability detection; initial post-install setup; may recommend or apply explicitly approved initial defaults.
- **Control Center:** ongoing runtime profiles, hardware-specific controls, per-game settings, user overrides, diagnostics, history and rollback.
- **NØVA Autopilot (future):** policy-driven orchestrator that evaluates this catalog, detects applicability, plans actions, asks for approval where required, applies supported changes, verifies outcomes and rolls back safely.

CPU scheduling, power plans, GPU tuning, RAM tuning, storage tuning, network tuning and gaming-specific security trade-offs are excluded from offline ISO customization.

## 3. Evidence and confidence vocabulary

The word “verified” must not be used to imply that a setting improves FPS unless an independent, reproducible benchmark demonstrates that improvement on the relevant hardware and workload.

| Evidence level | Meaning |
|---|---|
| `DOCUMENTED` | Official vendor/platform documentation describes the feature or behavior. |
| `MECHANISM_KNOWN` | The technical mechanism is understood, but benefit depends on workload/platform. |
| `BENCHMARK_REQUIRED` | The setting is plausible but must be A/B tested on target hardware. |
| `NO_GENERAL_BENEFIT` | No reliable universal performance gain is established. |
| `RISKY` | Can reduce security, stability, compatibility or reliability; do not automate by default. |
| `DEPRECATED_OR_UNSUPPORTED` | Avoid for current Windows 11 Pro unless a specific supported use case is proven. |

A vendor document proves that a feature exists or works as described; it does not prove that enabling it improves every game or computer.

## 4. Recommendation classes

- `KEEP`: preserve Windows/OEM defaults.
- `ENABLE_DEFAULT`: enable when supported and consistent with Windows defaults.
- `OPTIONAL_RUNTIME`: user-selectable post-install option.
- `HARDWARE_SPECIFIC`: apply only after positive capability detection.
- `PER_GAME`: configure in a game or driver profile, never globally.
- `EXPERIMENTAL`: disabled by default; benchmark and rollback required.
- `DO_NOT_APPLY`: do not include in an automated optimization.
- `PROTECTED`: never disable/remove as a gaming tweak.

## 5. Document map

| File | Scope |
|---|---|
| [POLICY_AND_CATALOG_SCHEMA.md](POLICY_AND_CATALOG_SCHEMA.md) | Rules, metadata schema, Autopilot contract |
| [CPU_SCHEDULING.md](CPU_SCHEDULING.md) | Windows scheduler, core parking, SMT, CPPC, priorities, timers |
| [POWER_MANAGEMENT.md](POWER_MANAGEMENT.md) | Power modes, boost, EPP, C-states, PCIe/USB power |
| [GPU_GRAPHICS.md](GPU_GRAPHICS.md) | NVIDIA/AMD/Intel, HAGS, ReBAR, latency, shader cache |
| [GAMING_FEATURES_DISPLAY.md](GAMING_FEATURES_DISPLAY.md) | Game Mode, Game Bar, DVR, VRR, HDR, windowed/fullscreen |
| [MEMORY.md](MEMORY.md) | Pagefile, commit, memory compression, standby list, RAM profiles |
| [STORAGE.md](STORAGE.md) | SSD/NVMe, TRIM, Optimize Drives, DirectStorage, cache |
| [NETWORK.md](NETWORK.md) | NIC, RSS, interrupt moderation, TCP/IP, Wi-Fi/Ethernet |
| [SECURITY_COMPATIBILITY.md](SECURITY_COMPATIBILITY.md) | Defender, VBS/HVCI, anti-cheat, services, drivers |
| [BENCHMARKING.md](BENCHMARKING.md) | Reproducible test methodology and acceptance gates |
| [SOURCES.md](SOURCES.md) | External source register |

## 6. Global product recommendations

1. Preserve Windows defaults when there is no measurable reason to change them.
2. Prefer supported Windows APIs, documented settings and vendor control interfaces over undocumented registry modifications.
3. Do not equate lower power consumption, lower latency, higher average FPS and better frame-time consistency; they are separate outcomes.
4. Never trade security, updateability, recovery or anti-cheat compatibility for an unproven FPS claim.
5. Every mutation must be capability-gated, recorded, reversible and independently verifiable.
6. No global setting should be applied when a per-game setting is the correct scope.
7. Do not promise performance improvements without measured before/after evidence.
8. Keep OEM firmware and laptop thermal/power policy intact unless the OEM exposes a supported interface.
9. Treat driver updates and Windows builds as test variables; do not automatically install optional drivers solely for gaming.
10. The user must retain control over disruptive, security-relevant and firmware-level changes.

## 7. Overall status

- Research/catalog: prepared from official Microsoft, AMD, Intel and NVIDIA documentation plus measurement-tool documentation.
- Product baseline: proposed in each domain document.
- Hardware validation: not performed on the user's target machines.
- Windows 11 Pro build matrix: not yet pinned.
- Implementation: not started.
- NØVA Autopilot: future consumer of this specification, not assumed to exist.
