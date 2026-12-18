# Power Management

## Executive recommendation

Use native Windows 11 power modes and preserve platform/OEM power management. The Gaming profile may offer Windows **Best performance** as an explicit user choice. Do not install Ultimate Performance or force aggressive boost/EPP values globally.

## Catalog

| ID | Setting | Recommendation | Evidence | Notes |
|---|---|---|---|---|
| PWR-001 | Windows Power Mode | `ENABLE_DEFAULT` / `OPTIONAL_RUNTIME` | `DOCUMENTED` | Use native Best power efficiency / Balanced / Best performance modes where supported. |
| PWR-002 | Balanced default | `KEEP` | `DOCUMENTED` | Suitable universal default; do not replace blindly. |
| PWR-003 | Best performance | `OPTIONAL_RUNTIME` | `DOCUMENTED` | Offer in Gaming profile; user can revert. It is not a guaranteed FPS boost. |
| PWR-004 | Ultimate Performance plan | `DO_NOT_APPLY` by default | `NO_GENERAL_BENEFIT` | May be unavailable or unsuitable on Modern Standby systems; no universal gain. |
| PWR-005 | Minimum processor state | `KEEP` | `NO_GENERAL_BENEFIT` | No blanket 100% minimum. |
| PWR-006 | Maximum processor state | `KEEP` | `DOCUMENTED` | Preserve normal maximum capability; intentional user cap is a separate thermal/battery control. |
| PWR-007 | Processor boost mode | `KEEP` | `BENCHMARK_REQUIRED` | Preserve Windows/vendor default. Do not globally disable boost or force Aggressive. |
| PWR-008 | Energy Performance Preference (EPP) | `HARDWARE_SPECIFIC` | `DOCUMENTED` | Only expose if platform supports the relevant CPPC interface. Any profile values require device-specific benchmarking. |
| PWR-009 | Processor autonomous mode | `KEEP` | `HARDWARE_SPECIFIC` | Preserve platform-managed autonomous performance where supported. |
| PWR-010 | CPU C-States | `KEEP` | `MECHANISM_KNOWN` | BIOS/firmware-level; do not disable. |
| PWR-011 | Power Throttling | `KEEP` | `MECHANISM_KNOWN` | Do not disable globally; background efficiency is not a gaming defect. |
| PWR-012 | Active Cooling Policy | `KEEP` | `HARDWARE_SPECIFIC` | Respect OEM/firmware fan and thermal controls. |
| PWR-013 | PCIe Link State Power Management | `KEEP` | `BENCHMARK_REQUIRED` | Do not disable globally; test only for a diagnosed device/latency issue. |
| PWR-014 | USB Selective Suspend | `KEEP` | `DOCUMENTED` | Preserve; disable only as a targeted troubleshooting step for a proven peripheral issue. |
| PWR-015 | AC/DC profile separation | `ENABLE_DEFAULT` | `DOCUMENTED` | Laptop policy must distinguish plugged-in and battery operation. |
| PWR-016 | AMD Ryzen Power Plan | `HARDWARE_SPECIFIC` | `DOCUMENTED` | Follow current AMD chipset guidance; do not install legacy plan universally. |
| PWR-017 | Intel Dynamic Tuning | `KEEP` | `HARDWARE_SPECIFIC` | Preserve OEM-managed laptop thermal/power stack. |

## Profile intent

| Profile | Recommended intent |
|---|---|
| Gaming | Offer native Best performance mode; do not force boost/EPP/PCIe/USB changes. |
| Streaming | Preserve stable CPU/GPU boost and capture/audio/network scheduling; benchmark combined workload. |
| Everyday | Balanced/native Windows policy. |
| Battery saver (where applicable) | Respect Windows/OEM battery policy; do not silently override. |

No fixed EPP numbers are prescribed in this document. EPP is a preference input, not a direct clock-frequency lock. Platform support and firmware behavior differ.

## Implementation notes

- Prefer supported Windows power-mode interfaces and `powercfg` for discovery/diagnostics.
- Capture the active scheme and overlay state before any change.
- Preserve per-AC and per-DC values.
- Do not create a custom plan unless a measurable requirement cannot be met with native modes.
- Avoid changing hidden settings by GUID without an explicit compatibility matrix.
- Do not manipulate BIOS/UEFI settings from Autopilot.

## Useful read-only diagnostics

- `powercfg /list`
- `powercfg /getactivescheme`
- `powercfg /query`
- `powercfg /qh`
- `powercfg /a`
- `powercfg /requests`
- `powercfg /energy`
- `powercfg /sleepstudy` (where supported)
- `powercfg /systemsleepdiagnostics` (where supported)

## Sources

See [SOURCES.md](SOURCES.md), particularly Microsoft power setting and Modern Standby documentation and AMD chipset support.
