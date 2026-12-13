# WIZ-08 – Wizard Completion and Recovery

Status: IMPLEMENTATION AUDIT REQUIRED.

Completion page must accurately show success/failure, final output path, relevant edition/build, build summary and useful log/diagnostic location. Never show success before verifying final artifact.

On failure preserve diagnostics and configuration where safe, identify failed stage, allow safe retry and clear stale success state. Do not blindly retry non-idempotent operations.

Verify back navigation, dashboard return, reopening completed projects, restoring incomplete projects, missing output and missing/changed source handling.

Acceptance: status reflects actual result; output exists and is verified; errors actionable; retries do not reuse unsafe temporary state; project restores consistently; localization complete.
