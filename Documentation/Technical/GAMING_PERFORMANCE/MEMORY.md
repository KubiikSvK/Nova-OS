# RAM & Memory Management

## Executive recommendation

Leave Windows memory management intact. Do not disable the pagefile, memory compression, SysMain or standby caching as generic gaming tweaks. The valuable feature is diagnostics and warning before memory/commit exhaustion.

## Catalog

| ID | Setting | Recommendation | Evidence | Notes |
|---|---|---|---|---|
| MEM-001 | System-managed pagefile | `KEEP` | `DOCUMENTED` | Preserves commit capacity and can support crash dumps. |
| MEM-002 | Disable pagefile | `DO_NOT_APPLY` | `RISKY` | Can exhaust commit limit and break apps or crash-dump support. |
| MEM-003 | Fixed pagefile size | `DO_NOT_APPLY` by default | `BENCHMARK_REQUIRED` | No universal benefit; system-managed sizing is the safe baseline. |
| MEM-004 | Memory compression | `KEEP` | `MECHANISM_KNOWN` | Windows feature; do not disable globally. |
| MEM-005 | Standby list clearing | `DO_NOT_APPLY` | `NO_GENERAL_BENEFIT` | Standby memory is cache/reclaimable memory, not inherently wasted RAM. |
| MEM-006 | SysMain | `KEEP` | `MECHANISM_KNOWN` | Do not disable as a blanket gaming tweak. |
| MEM-007 | RAMMap / memory diagnostics | `OPTIONAL_RUNTIME` | `DOCUMENTED` | Read-only diagnostic support for advanced troubleshooting. |
| MEM-008 | XMP / EXPO | `DO_NOT_APPLY` automatically | `HARDWARE_SPECIFIC` | BIOS/UEFI memory overclock profile; user/OEM controlled, stability testing required. |
| MEM-009 | RAM timings / frequency tuning | `DO_NOT_APPLY` | `RISKY` | Firmware-level tuning, not Windows optimization. |
| MEM-010 | Large pages / lock pages | `DO_NOT_APPLY` globally | `NO_GENERAL_BENEFIT` | Application-specific privileges and memory behavior. |
| MEM-011 | Memory integrity / HVCI | See Security catalog | `PROTECTED` by default | Security decision, not a casual memory tweak. |
| MEM-012 | Game process memory priority | `DO_NOT_APPLY` globally | `BENCHMARK_REQUIRED` | Avoid generic priority hacks. |

## Required diagnostics

Collect:
- Physical memory capacity and speed (reported values only; do not infer XMP state without reliable source).
- Available memory, in-use memory and cached/standby memory.
- Commit charge and commit limit.
- Pagefile configuration and current usage.
- Per-process working set and private bytes where available.
- Memory pressure and hard-fault indicators during benchmark.

## Important distinctions

- Free RAM is not the objective; Windows uses available memory for cache and reclaims it when needed.
- Pagefile usage does not mean Windows is “slow” or that RAM is insufficient by itself.
- Commit limit is physical RAM plus pagefile backing. Running out of commit can cause hangs and failures.
- Game loading and stutter can be caused by shader compilation, storage, CPU, GPU, drivers or memory pressure; clearing standby list is not a universal fix.

## NØVA recommendations

- Keep system-managed pagefile.
- Keep memory compression and normal cache behavior.
- Do not include RAM cleaner utilities.
- Do not periodically empty standby list.
- Provide warnings for sustained high commit usage and low free storage for pagefile growth.
- Any BIOS memory profile changes must remain outside Autopilot.

## Sources

See [SOURCES.md](SOURCES.md), especially Microsoft pagefile documentation and Sysinternals RAMMap.
