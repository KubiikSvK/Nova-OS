# Policy, Catalog Schema and Autopilot Contract

## 1. Non-negotiable architecture

The universal ISO remains hardware- and usage-profile-neutral. This catalog is exclusively for post-install behavior.

| Component | Responsibility |
|---|---|
| Builder | No hardware-specific performance mutations. May package signed catalog data if architecture later approves it, but must not branch ISO output by usage profile. |
| Welcome Engine | Read-only inventory, capability detection, compatibility checks, initial recommendations and approved first-run setup. |
| Control Center | User-facing runtime profile management, per-device/per-game controls, change history, rollback and diagnostics. |
| Future NØVA Autopilot | Evaluate declarative policies and coordinate safe, auditable operations across supported components. |

## 2. Catalog item schema

Every tweak must be represented as data before it can be implemented. Suggested fields:

```json
{
  "id": "GPU-NVIDIA-LOW-LATENCY-001",
  "name": "NVIDIA Low Latency Mode",
  "domain": "GPU",
  "scope": "PER_GAME",
  "recommendation": "OPTIONAL_RUNTIME",
  "evidence": "DOCUMENTED",
  "implementationStatus": "NOT_IMPLEMENTED",
  "runtimeValidation": "NOT_TESTED",
  "supportedOS": ["Windows 11 Pro"],
  "hardwarePredicates": ["NVIDIA GeForce GPU", "supported driver"],
  "gamePredicates": ["game does not expose NVIDIA Reflex"],
  "defaultState": "driver_default",
  "desiredState": "user_selected",
  "risk": ["possible throughput trade-off"],
  "requiresAdmin": false,
  "requiresReboot": false,
  "rollback": "restore captured per-application driver profile",
  "verification": "read back driver profile and run controlled latency test",
  "sources": ["https://www.nvidia.com/..."]
}
```

The schema is illustrative, not an approved serialization contract. It must be versioned and validated before implementation.

## 3. Required lifecycle for any mutation

1. **Discover:** collect OS build, device model, CPU/GPU/NIC/storage identities, driver versions, power capabilities and relevant game/application data.
2. **Evaluate:** check applicability, prerequisites, conflicts, user preferences and protected-state rules.
3. **Plan:** produce a human-readable plan with expected effects, risks, reboot requirements and rollback method.
4. **Snapshot:** capture exact prior state and ownership metadata before writing.
5. **Apply:** use the narrowest supported API and only the intended setting scope.
6. **Verify:** read the setting back; verify the relevant service/device/game still works.
7. **Measure:** benchmark only where the claimed benefit is performance-related.
8. **Record:** write a durable audit event with timestamp, actor, policy version, before/after state and result.
9. **Rollback:** restore the exact prior state if verification fails, the user requests it, or a safety rule triggers.

No action may be reported as successful before read-back verification.

## 4. Safety classes

- **S0 — Read-only:** inventory, diagnostics, benchmark capture.
- **S1 — Reversible user preference:** per-game graphics profile, Windows power mode.
- **S2 — System setting:** power policy, service configuration, network adapter advanced setting. Requires snapshot and rollback.
- **S3 — Security/boot/driver/firmware:** VBS, HVCI, Secure Boot, BIOS, driver replacement. Never auto-apply as a gaming optimization.
- **S4 — Destructive/unsupported:** remove protected Windows components, disable Defender/Firewall/Update/Recovery, undocumented boot hacks. Prohibited.

## 5. Conflicts and precedence

1. Explicit user setting.
2. OEM firmware / thermal / power policy.
3. Application- or game-specific settings.
4. NØVA runtime profile.
5. Windows defaults.

A lower-precedence policy must not overwrite a higher-precedence setting. Autopilot must not continuously fight Windows Update, an OEM service or the user's own changes.

## 6. Profiles are intent, not fixed registry bundles

- **Gaming:** prioritize stable frame pacing and responsiveness while respecting thermal and power limits.
- **Streaming:** preserve game performance while protecting encoder, capture, audio and network workloads.
- **Everyday:** balanced responsiveness, efficiency and quiet operation.
- **Custom:** user-controlled overrides.

Profiles must be composed from capability-aware policies. A profile is not a fixed set of registry values applied to every PC.

## 7. Data and privacy

Inventory should collect only information needed to evaluate a setting. Do not upload hardware identifiers, installed-game lists, benchmark telemetry or user paths without clear consent. Local operation should be possible. Logs must not contain credentials, tokens or unrelated personal data.

## 8. Required status vocabulary

Use distinct values:
- `PROPOSED`
- `APPROVED`
- `IMPLEMENTED`
- `IMPLEMENTED_NOT_RUNTIME_VERIFIED`
- `RUNTIME_VERIFIED`
- `BENCHMARK_VERIFIED`
- `REJECTED`
- `DEPRECATED`

A source citation is not an implementation status. A passing unit test is not a runtime verification. A successful runtime change is not proof of performance gain.
