# NØVA ecosystem overview

**Status: baseline synthesized from supplied project documentation; verify against current repository.**

The supplied documentation describes three related Windows applications and a shared contracts project:

| Area | Intended responsibility | Evidence in supplied docs | Confidence |
|---|---|---|---|
| NØVA OS Builder | Windows media acquisition/inspection, configuration and build workflow | Builder architecture/status, Fido and image inspection references | Partial / unverified against current code |
| NØVA Control Center | Companion control/configuration experience | Separate project docs and audit history | Unverified |
| NØVA Welcome | Post-install / first-run user experience | Separate project docs and audit history | Unverified |
| Shared Contracts | Shared model types between NØVA applications | Windows source model reference | Unverified |

The repository-level product vision and exact ownership boundaries must be imported from the original Vision pack before being declared final.

## Dependency principles

- Keep presentation, application logic, domain models and infrastructure responsibilities separated.
- Shared contracts contain only genuinely shared types; avoid duplicating models across apps.
- Do not infer that similarly named services in multiple applications are interchangeable.
- Do not claim a cross-project dependency unless confirmed by actual project references.
- Product-level future architecture is not current implementation evidence.
