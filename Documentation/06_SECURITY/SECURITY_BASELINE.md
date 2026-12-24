# Security baseline

**Status: synthesized from supplied workflow and dated audit. Not a current security certification.**

- Do not weaken Defender, Firewall, UAC, SmartScreen, Secure Boot, TPM or anti-cheat compatibility controls as a side effect of optimization.
- Validate filesystem paths before filesystem/network/process operations; reject traversal and rooted-path escapes.
- Use argument-list process invocation rather than shell-concatenated command strings.
- Propagate cancellation and clean up temporary files safely.
- Do not persist, log or export secrets or sensitive activation/OEM-key material.
- Treat SHA-256 as a content fingerprint, not proof of publisher authenticity.
- A hash check immediately before launching a script is best-effort if a TOCTOU replacement window remains; signatures or embedded resources provide stronger provenance.
- Pin external scripts/tools and record upstream source, version/commit, license and verification method.
- Never treat a successful build as a security audit.

See `ENGINEERING_SECURITY_AUDIT_BASELINE_2026-12-13.md` for the dated source audit. Its findings are historical until revalidated.
