# Storage & Game Loading

## Executive recommendation

Preserve Windows storage maintenance. Ensure TRIM and scheduled Optimize Drives remain operational. Use supported NVMe drivers/firmware and sufficient free space. Do not promise that a faster SSD increases in-game FPS; benefits are usually loading/streaming-related and game-dependent.

## Catalog

| ID | Setting | Recommendation | Evidence | Notes |
|---|---|---|---|---|
| STO-001 | SSD TRIM | `ENABLE_DEFAULT` / `KEEP` | `DOCUMENTED` | Preserve Windows SSD optimization. |
| STO-002 | Optimize Drives schedule | `KEEP` | `DOCUMENTED` | Windows handles HDD defrag and SSD retrim appropriately. |
| STO-003 | Manual defrag of SSD | `DO_NOT_APPLY` | `DOCUMENTED` | Do not run conventional HDD defrag as a gaming tweak. Let Windows optimize the drive. |
| STO-004 | NVMe driver | `KEEP` / vendor-supported | `HARDWARE_SPECIFIC` | Use inbox or official vendor/OEM driver as appropriate; do not force generic driver changes. |
| STO-005 | NVMe firmware | `OPTIONAL_RUNTIME` | `HARDWARE_SPECIFIC` | User-approved vendor update after release-note and backup review. |
| STO-006 | Disk write caching | `KEEP` | `MECHANISM_KNOWN` | Do not disable globally; preserve device/OS defaults. |
| STO-007 | Windows Search indexing | `KEEP` | `NO_GENERAL_BENEFIT` | Do not disable globally for gaming. |
| STO-008 | SysMain / prefetch | `KEEP` | `MECHANISM_KNOWN` | No blanket disable. |
| STO-009 | DirectStorage | `KEEP` / capability detect | `DOCUMENTED` | Benefits require supported game and platform; not a universal Windows switch. |
| STO-010 | Game install location | `OPTIONAL_RUNTIME` | `MECHANISM_KNOWN` | Prefer healthy SSD/NVMe for titles that benefit; monitor capacity and thermal throttling. |
| STO-011 | Storage Sense / cleanup | `OPTIONAL_RUNTIME` | `MECHANISM_KNOWN` | User-controlled cleanup; never delete game saves/cache blindly. |
| STO-012 | Disable NTFS last access / obscure filesystem flags | `DO_NOT_APPLY` | `NO_GENERAL_BENEFIT` | Avoid broad registry/filesystem tweak packs. |
| STO-013 | Disable write-cache buffer flushing | `DO_NOT_APPLY` | `RISKY` | Data-loss risk on power loss; never use as a gaming tweak. |

## DirectStorage

DirectStorage is an application/game API and pipeline, not a global “FPS mode”. Microsoft feature requirements include an NVMe SSD, a supported Standard NVM Express Controller driver and a DirectX 12 GPU with Shader Model 6.0 support. A game must actually implement the feature. Its benefits concern asset I/O and decompression; do not promise higher average FPS for all games.

## Diagnostics

- Drive model, bus/interface and firmware.
- Health / SMART data through trusted vendor or Windows-supported interfaces.
- Free capacity and temperature where available.
- TRIM support/status.
- Optimize Drives schedule and last-run state.
- Read/write latency and queue depth during loading benchmarks.
- Check for thermal throttling and background I/O.

## Rejected tweaks

- Disable TRIM.
- Disable scheduled Optimize Drives.
- Force defrag on SSD.
- Disable write-cache flush safety.
- Move pagefile to a slow drive without evidence.
- Clear shader/game caches as routine maintenance.
- Claim DirectStorage boosts FPS in unsupported games.

## Sources

See [SOURCES.md](SOURCES.md), especially Microsoft Optimize Drives, DirectStorage and Windows storage feature requirements.
