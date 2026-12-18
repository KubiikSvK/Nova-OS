# CPU & Scheduling

## Executive recommendation

Preserve the Windows 11 scheduler and CPU vendor mechanisms. Do not apply generic CPU affinity, priority, timer or core-parking registry packs. The useful NØVA work is capability detection, chipset/driver health checks, diagnostics and carefully scoped optional controls.

## Catalog

| ID | Setting / tweak | Recommendation | Evidence | Rationale / constraints |
|---|---|---|---|---|
| CPU-001 | Windows CPU scheduler | `KEEP` | `DOCUMENTED` | Let Windows schedule threads using topology, priority and platform hints. |
| CPU-002 | Core Parking | `KEEP` | `MECHANISM_KNOWN` | Dynamic parking is a power/performance policy. Disabling it globally can increase idle power/heat without improving frame times. |
| CPU-003 | Minimum processor state | `KEEP` | `NO_GENERAL_BENEFIT` | Do not force 100%; it can raise idle power and temperature. |
| CPU-004 | Maximum processor state | `KEEP` | `DOCUMENTED` | Preserve 100% maximum availability unless a user deliberately caps performance for thermal/noise/battery reasons. |
| CPU-005 | SMT / Hyper-Threading | `KEEP` | `BENCHMARK_REQUIRED` | Do not disable globally; results vary by game and CPU. BIOS-level changes are outside Autopilot scope. |
| CPU-006 | Intel P/E-core scheduling | `KEEP` | `DOCUMENTED` | Preserve Windows and Intel Thread Director cooperation. Do not disable E-cores or force game affinity. |
| CPU-007 | AMD CPPC / Preferred Cores | `KEEP` | `DOCUMENTED` | Preserve CPPC and preferred-core reporting; validate supported AMD chipset driver installation. |
| CPU-008 | CPU affinity | `DO_NOT_APPLY` globally | `BENCHMARK_REQUIRED` | Per-process affinity can reduce scheduler flexibility and harm frame pacing. Advanced user override only. |
| CPU-009 | CPU Sets | `OPTIONAL_RUNTIME` | `MECHANISM_KNOWN` | Potential advanced app-scoped control; not a universal FPS tweak. |
| CPU-010 | Process priority | `KEEP` | `NO_GENERAL_BENEFIT` | Do not set all games to High; never set Realtime. |
| CPU-011 | `Win32PrioritySeparation` | `DO_NOT_APPLY` | `NO_GENERAL_BENEFIT` | Avoid generic registry recipes. |
| CPU-012 | MMCSS | `KEEP` | `DOCUMENTED` | Preserve multimedia scheduling behavior for audio, capture and games. |
| CPU-013 | `SystemResponsiveness` | `DO_NOT_APPLY` | `DOCUMENTED` | Microsoft documents constraints; values below 10 are clamped to 20 in the documented policy behavior. Do not set 0 as an alleged magic optimization. |
| CPU-014 | `GPU Priority` / `Scheduling Category` registry recipes | `DO_NOT_APPLY` | `NO_GENERAL_BENEFIT` | Do not apply undocumented or ineffective values globally. |
| CPU-015 | Timer resolution forcing | `DO_NOT_APPLY` | `NO_GENERAL_BENEFIT` | Avoid permanent high-resolution timer requests. Apps should request timing only when needed. |
| CPU-016 | HPET / `useplatformclock` | `DO_NOT_APPLY` | `BENCHMARK_REQUIRED` | Do not force platform clock or disable TSC behavior via boot configuration. |
| CPU-017 | Dynamic Tick / `disabledynamictick` | `KEEP` | `NO_GENERAL_BENEFIT` | Preserve Windows timer behavior. |
| CPU-018 | Background CPU throttling | `KEEP` | `MECHANISM_KNOWN` | Do not disable Power Throttling globally. Manage individual apps only if a measured use case exists. |
| CPU-019 | RSS/DPC CPU placement | See Network catalog | `HARDWARE_SPECIFIC` | Avoid manually pinning network processing without evidence. |

## Platform-specific handling

### Intel
- Detect CPU family/model and hybrid topology.
- Preserve Intel Thread Director support and Windows scheduling.
- Do not disable E-cores, SMT or park/unpark cores globally.
- Do not force games onto P-cores automatically.
- Treat Intel Dynamic Tuning as OEM/platform-managed, especially on laptops.

### AMD
- Detect CPU family/model and platform.
- Check AMD chipset driver state and version against the current official AMD package.
- Preserve CPPC / preferred-core mechanisms.
- Do not install old Ryzen Balanced power plans as a generic tweak.
- Do not manipulate CPPC registers or preferred-core masks.

## Diagnostics

Read-only diagnostics may capture:
- CPU model, logical/physical core topology and hybrid layout.
- BIOS/UEFI version and chipset driver package version.
- Active power mode and relevant processor power settings.
- Per-process CPU usage and thread count during benchmark.
- Effective clocks, package power and temperature where supported by reliable telemetry.

## Rejected internet tweaks

Do not include as defaults:
- Disable SMT / Hyper-Threading.
- Disable E-cores.
- Disable Core Parking.
- Set minimum processor state to 100%.
- Force High or Realtime priority.
- Set CPU affinity for all games.
- `SystemResponsiveness=0`.
- `Win32PrioritySeparation` magic values.
- Force HPET, disable HPET or disable Dynamic Tick.
- Permanent timer-resolution utilities.

## Sources

See [SOURCES.md](SOURCES.md), especially Microsoft Windows performance/power documentation, AMD chipset documentation and Intel hybrid architecture documentation.
