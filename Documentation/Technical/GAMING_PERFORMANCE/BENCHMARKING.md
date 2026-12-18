# Benchmarking & Verification Methodology

## 1. Purpose

A tweak is not “verified” because it is popular, documented or produces a different registry value. NØVA must separate:
- Feature correctness.
- Runtime compatibility.
- Measured performance impact.
- User-perceived benefit.

## 2. Measurement dimensions

Capture the dimensions relevant to the claimed benefit:

| Dimension | Metrics |
|---|---|
| Throughput | Average FPS, median FPS |
| Frame pacing | 1% low, 0.1% low, frame-time distribution, p95/p99 frame time |
| Latency | End-to-end latency where measurable; render latency; input-to-display latency |
| CPU | Per-core utilization, effective clocks, package power, temperature, throttling flags |
| GPU | GPU busy, GPU time, utilization, clocks, power, temperature, VRAM use |
| Memory | RAM use, commit charge/limit, page faults, memory pressure |
| Storage | Load time, read latency, throughput, queue depth, temperature |
| Network | RTT, jitter, packet loss, loaded latency |
| Reliability | Crashes, driver resets, anti-cheat failures, audio/input issues, sleep/resume |

Do not use average FPS alone to evaluate latency or stutter claims.

## 3. Test protocol

1. Pin exact Windows build, patch level, GPU/CPU/NIC/storage drivers, BIOS and game build.
2. Record hardware, display refresh rate, resolution, graphics settings, game API and background apps.
3. Use a repeatable built-in benchmark or deterministic workload.
4. Reboot or standardize warm-up state before each test series.
5. Run baseline at least three times; run each candidate setting at least three times.
6. Alternate A/B order where practical to reduce thermal/order bias.
7. Keep ambient conditions and power source consistent.
8. Record temperature, power and throttling; a short boost spike is not a stable result.
9. Compare medians and distributions, not one best run.
10. Revert the setting and repeat if the result is suspicious.
11. Test a representative set of supported hardware and games before promoting a tweak to a default.
12. Run stability, sleep/resume, audio, network, capture and anti-cheat checks after system-level changes.

## 4. Acceptance gates

Suggested minimum gates (to be refined by product owner and test data):

- No crash, BSOD, driver reset, anti-cheat failure or broken Windows servicing.
- No regression in p99 frame time beyond measurement noise.
- No meaningful regression in 1% low or latency for the target workload.
- Claimed improvement must exceed run-to-run variance and be reproducible.
- Power/thermal cost must be disclosed.
- Result must be scoped to the hardware/driver/game combinations actually tested.
- A feature with no measurable benefit remains optional or is rejected.

No global numeric threshold is asserted here because benchmark noise and workload differ. The benchmark implementation must establish confidence intervals and minimum detectable effect for each metric.

## 5. Tools

- **PresentMon:** capture frame presentation, GPU busy/time and related frame metrics. Use a pinned release and document capture mode.
- **Windows Performance Recorder / Analyzer:** deep ETW diagnosis when a regression requires investigation.
- **Task Manager / Performance Monitor:** basic utilization, commit and process telemetry.
- **RAMMap:** memory allocation analysis.
- **powercfg:** power and sleep diagnostics.
- **Vendor telemetry:** NVIDIA/AMD/Intel tools only where needed; record tool/version and sensor source.
- **In-game benchmark:** preferred for repeatability when deterministic and representative.

## 6. Test matrix

At minimum, test:
- AMD desktop, Intel desktop, hybrid Intel laptop and AMD laptop where supported.
- NVIDIA, AMD Radeon and Intel Arc/integrated graphics where applicable.
- Desktop AC operation and laptop AC/DC behavior.
- GPU-bound, CPU-bound and mixed workloads.
- Competitive low-latency game, graphically demanding game and streaming/capture workload.
- Borderless/windowed and exclusive fullscreen where the game supports both.
- VRR on/off where supported.

The project does not claim support for every matrix combination until it has evidence.

## 7. Results record

Each test record must include:
- Tweak ID and catalog version.
- Hardware IDs/model names and firmware.
- OS build and update revision.
- Driver versions.
- Game build and benchmark scene.
- Baseline and candidate settings.
- Raw capture paths and checksums.
- Summary metrics and run count.
- Ambient/thermal notes.
- Crashes/compatibility observations.
- Conclusion: `NO_EFFECT`, `POSITIVE`, `NEGATIVE`, `MIXED`, `INCONCLUSIVE`.
- Supported scope and rollback evidence.

## 8. Sources

- Microsoft Windows testing methodology.
- Intel PresentMon documentation.
- Microsoft Windows Performance Toolkit documentation.
