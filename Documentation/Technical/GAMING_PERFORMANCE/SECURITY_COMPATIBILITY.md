# Security, Windows Components & Anti-Cheat Compatibility

## Executive recommendation

Security and anti-cheat compatibility are hard constraints, not optional FPS trade-offs. Keep Defender, Firewall, Windows Update, Recovery, Secure Boot/TPM support and core gaming/input services intact. Never disable VBS/HVCI automatically to chase unverified FPS.

## Catalog

| ID | Component / setting | Recommendation | Evidence | Notes |
|---|---|---|---|---|
| SEC-001 | Microsoft Defender real-time protection | `PROTECTED` | `DOCUMENTED` | Do not disable. |
| SEC-002 | Defender exclusions for game folders | `DO_NOT_APPLY` by default | `RISKY` | Every exclusion reduces protection. Only narrowly scoped, user-approved troubleshooting after evidence. |
| SEC-003 | Windows Firewall | `PROTECTED` | `DOCUMENTED` | Never disable globally. |
| SEC-004 | Windows Update / servicing | `PROTECTED` | `DOCUMENTED` | Preserve update and servicing infrastructure. |
| SEC-005 | Windows Recovery / System Restore | `PROTECTED` | `MECHANISM_KNOWN` | Do not disable recovery to reclaim resources. |
| SEC-006 | VBS | `KEEP` | `DOCUMENTED` | Security boundary; any performance impact is hardware/build-specific and must not be treated as a generic tweak. |
| SEC-007 | Memory Integrity / HVCI | `KEEP` | `DOCUMENTED` | Preserve unless user makes an informed security decision for a diagnosed compatibility case. |
| SEC-008 | Credential Guard | `KEEP` | `DOCUMENTED` | Security feature; not a gaming toggle. |
| SEC-009 | Secure Boot / TPM | `PROTECTED` | `DOCUMENTED` | Preserve. Do not bypass/disable as gaming optimization. |
| SEC-010 | Xbox Gaming Services | `PROTECTED` | `DOCUMENTED` | Preserve for Xbox/Game Pass and game dependencies. |
| SEC-011 | GameInput | `PROTECTED` | `DOCUMENTED` | Preserve for supported game input paths. |
| SEC-012 | XblAuthManager / XblGameSave / XboxNetApiSvc / XboxGipSvc | `PROTECTED` | `MECHANISM_KNOWN` | Keep as established in NØVA services catalog. |
| SEC-013 | Anti-cheat drivers/services | `PROTECTED` | `HARDWARE_SPECIFIC` | Do not tamper, disable, inject or modify. |
| SEC-014 | Driver signature enforcement | `PROTECTED` | `RISKY` | Never weaken for performance. |
| SEC-015 | Hyper-V / virtualization | `KEEP` / user-controlled | `HARDWARE_SPECIFIC` | Do not turn off globally; can be needed for WSL, VMs, security and developer tools. |
| SEC-016 | Core Windows services | `PROTECTED` | `MECHANISM_KNOWN` | Event Log, WMI, Task Scheduler, Plug and Play, audio, network and servicing remain intact. |

## VBS and Memory Integrity

VBS uses hardware virtualization and the Windows hypervisor to isolate security-sensitive operations. Memory Integrity/HVCI moves kernel code-integrity decisions into a hypervisor-protected environment. Microsoft documents possible compatibility issues with some drivers and software and notes that performance behavior varies by CPU capability. This is a security feature with compatibility implications, not a blanket gaming optimization.

NØVA must:
- Detect current state and report it accurately.
- Never silently disable VBS/HVCI.
- Explain the security reduction if a user investigates a compatibility issue.
- Prefer updating incompatible drivers or resolving the game/driver issue.
- Require explicit user action for any security downgrade; Autopilot must not make this change.

## Defender exclusions

Microsoft explicitly warns that exclusions create protection gaps and should be used sparingly for a specific diagnosed issue. NØVA must never add broad exclusions for entire game libraries, Downloads, user profiles or drive roots. Do not add process exclusions as a speculative performance tweak.

## Anti-cheat requirements

- No injection, tampering, process hiding, kernel patching or driver manipulation.
- No disabling security features to evade anti-cheat checks.
- No removal of Xbox/GameInput dependencies.
- Test supported games and anti-cheat launch paths after any OS-level change.
- Maintain Secure Boot/TPM state where required by game/platform policy.

## Protected services

The prior NØVA Services & Background Tasks decisions remain authoritative. Do not reclassify protected services as “gaming bloat”. In particular, keep Windows Update/servicing, Defender, Firewall, Recovery, WMI, Event Log, Task Scheduler, Plug and Play, audio, network and Xbox/GameInput dependencies.

## Sources

See [SOURCES.md](SOURCES.md), especially Microsoft VBS/HVCI and Defender exclusion documentation.
