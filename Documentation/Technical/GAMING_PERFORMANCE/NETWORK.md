# Network & Online Gaming

## Executive recommendation

Do not use generic “gaming TCP registry” packs. Preserve Windows TCP auto-tuning and NIC driver defaults. Prefer a stable wired connection where practical; diagnose packet loss, jitter, bufferbloat, Wi-Fi interference and routing before changing adapter parameters.

## Catalog

| ID | Setting | Recommendation | Evidence | Notes |
|---|---|---|---|---|
| NET-001 | TCP receive window auto-tuning | `KEEP` | `DOCUMENTED` | Disabling can reduce throughput; not a generic latency fix. |
| NET-002 | Receive Side Scaling (RSS) | `KEEP` | `DOCUMENTED` | Distributes receive processing across CPUs when supported. |
| NET-003 | Interrupt moderation | `KEEP` / `HARDWARE_SPECIFIC` | `DOCUMENTED` | Throughput/CPU vs latency trade-off; do not globally set minimum/disabled. |
| NET-004 | Receive/transmit buffers | `KEEP` / `HARDWARE_SPECIFIC` | `BENCHMARK_REQUIRED` | Driver and workload dependent. |
| NET-005 | Energy Efficient Ethernet / NIC power saving | `KEEP` | `BENCHMARK_REQUIRED` | Disable only for a diagnosed link-negotiation/latency issue on a specific adapter. |
| NET-006 | Wi-Fi power saving | `KEEP` / device-specific | `BENCHMARK_REQUIRED` | Do not globally disable; laptop battery and adapter driver matter. |
| NET-007 | Ethernet vs Wi-Fi | `OPTIONAL_USER_GUIDANCE` | `MECHANISM_KNOWN` | Wired may reduce local wireless variability, but cannot fix ISP/server routing. |
| NET-008 | DNS server changes | `DO_NOT_APPLY` automatically | `NO_GENERAL_BENEFIT` | DNS affects name resolution, not established game-session latency. |
| NET-009 | Nagle / TCPNoDelay registry changes | `DO_NOT_APPLY` globally | `NO_GENERAL_BENEFIT` | Game protocol and application behavior determine relevance; global registry recipes are not justified. |
| NET-010 | NetworkThrottlingIndex | `DO_NOT_APPLY` | `NO_GENERAL_BENEFIT` | Avoid folklore registry values. |
| NET-011 | QoS packet scheduler | `KEEP` | `NO_GENERAL_BENEFIT` | Do not remove Windows QoS components as a gaming tweak. |
| NET-012 | Firewall | `PROTECTED` | `RISKY` | Never disable for gaming performance. |
| NET-013 | VPN / proxy | `OPTIONAL_USER_GUIDANCE` | `MECHANISM_KNOWN` | Can improve or worsen route; test specific route, not a universal tweak. |
| NET-014 | NIC driver | `KEEP` / approved update | `HARDWARE_SPECIFIC` | Use OEM/NIC vendor supported driver and rollback path. |

## Important distinctions

- **Ping/RTT:** time to server and back; largely determined by physical distance, routing and congestion.
- **Jitter:** variation in latency; often more important to perceived consistency than a tiny average ping change.
- **Packet loss:** missing packets; diagnose local Wi-Fi, cabling, router, ISP and server separately.
- **Bufferbloat:** latency under load; usually addressed at router queue management/uplink shaping, not a Windows registry tweak.
- **DNS:** normally only involved in resolving service names before the connection is established.
- **Bandwidth:** more bandwidth does not automatically mean lower ping.

## Diagnostics

- Adapter model, link speed, driver version and connection type.
- `Get-NetAdapter`, `Get-NetAdapterAdvancedProperty`, `Get-NetTCPSetting`, `Get-NetOffloadGlobalSetting` as read-only inventory where supported.
- Continuous latency/jitter and packet-loss tests to router and game-region endpoints.
- Compare idle and loaded latency.
- Record Wi-Fi band/channel/signal and Ethernet negotiated link.
- Do not run invasive network reset commands automatically.

## Rejected tweaks

- Set TCP auto-tuning to disabled.
- Set `NetworkThrottlingIndex=FFFFFFFF` as a universal tweak.
- Force `TcpAckFrequency` / `TCPNoDelay` globally.
- Disable RSS, checksum offload or Large Send Offload without diagnosis.
- Disable interrupt moderation globally.
- Change DNS with claims of lowering in-match ping.
- Disable Firewall or QoS.

## Sources

See [SOURCES.md](SOURCES.md), especially Microsoft network adapter performance tuning and RSS documentation.
