# Claude Code / NØVA Autopilot Handoff

## Objective

Implement the approved gaming-performance catalog in a safe, modular, testable way after explicit implementation authorization. This document set is the product/engineering input; it is not permission to start modifying Windows settings.

## Required first actions

1. Read `Documentation/Technical/VISION_BASELINE.md`.
2. Read `Documentation/Technical/ARCHITECTURE.md`, `ARCHITECTURE_DECISIONS.md`, `APPLICATIONS.md`, `SECURITY_AND_TRUST.md` and `KNOWN_GAPS_AND_ROADMAP.md`.
3. Read this entire `GAMING_PERFORMANCE/` directory.
4. Confirm the current branch is `worktree-enable-windows-targeting`; never switch to `main` implicitly.
5. Audit the current code and Windows API support before proposing implementation.
6. Produce an AS-IS vs TO-BE gap report before editing code.
7. Do not modify the frozen vision baseline. Amendments require explicit product-owner approval.
8. Do not modify Builder's offline ISO behavior to add hardware-specific performance tuning.

## Suggested implementation sequence

### Phase A — Read-only capability inventory
- OS edition/build/architecture.
- CPU/GPU/NIC/storage identifiers and driver versions.
- Display topology, refresh rate, HDR/VRR support.
- Power mode and power scheme state.
- Memory capacity/commit/pagefile state.
- VBS/HVCI/Secure Boot/TPM state.
- Supported feature predicates.

No writes in this phase.

### Phase B — Catalog model and policy evaluator
- Versioned declarative tweak catalog.
- Typed capability predicates.
- Risk/safety class.
- User intent/profile.
- Conflict and precedence evaluator.
- Explainable plan output.

No writes to OS in this phase.

### Phase C — Diagnostics and benchmark integration
- Read-only snapshots.
- PresentMon integration or documented external capture workflow.
- Baseline/result records.
- No automatic claims of FPS improvement.

### Phase D — Reversible runtime operations
- Implement only approved `S1`/`S2` items.
- Snapshot, apply, read back, audit, rollback.
- Use supported APIs and narrowly scoped settings.
- Do not implement `S3`/`S4` security/firmware/destructive changes as Autopilot actions.

### Phase E — User interface
- Explain why a setting applies or does not apply.
- Show expected benefit, evidence level, risks and rollback.
- Let users inspect proposed changes before applying.
- Distinguish “recommended” from “measured on this machine”.

## Hard prohibitions

- No bulk registry packs.
- No disabling Defender, Firewall, Windows Update, Recovery, VBS/HVCI or anti-cheat components as a default gaming tweak.
- No forced HPET/timer/BCD modifications.
- No automatic BIOS/UEFI changes, CPU overclock, GPU overclock or RAM XMP/EXPO changes.
- No global affinity/priority changes.
- No automatic driver update or replacement without explicit consent.
- No profile-specific ISO variants.
- No undocumented API or unsupported registry behavior without a reviewed ADR and tests.

## Acceptance criteria

- Catalog data validates against a versioned schema.
- Every mutation has applicability, snapshot, read-back verification and rollback.
- Unsupported features are skipped with an explanation, not treated as errors or forced.
- A dry-run plan is available.
- User overrides take precedence and are not overwritten by later profile refresh.
- No setting is called “FPS verified” without reproducible benchmark evidence.
- Runtime tests cover supported Windows 11 Pro builds and representative hardware.
- All changes have unit tests, integration tests where feasible, and rollback tests.
- Documentation is updated with actual implementation status, not optimistic claims.

## Product-owner gate

The catalog recommendations are proposed product defaults. Before implementing any mutation, the product owner must approve the implementation scope. Research and documentation alone do not authorize system changes.
