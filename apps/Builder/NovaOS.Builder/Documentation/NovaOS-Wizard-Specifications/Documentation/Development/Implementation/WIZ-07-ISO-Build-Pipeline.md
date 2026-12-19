# WIZ-07 – ISO Build Pipeline

Status: EXISTING IMPLEMENTATION REPORTED – FULL AUDIT REQUIRED.

Audit the existing pipeline; do not assume it is missing. Verify source validation, configuration validation, isolated working directory, mount/servicing operations, DISM or other existing servicing, process exit codes, diagnostics, cancellation, timeout, cleanup, output ISO creation, path conflicts and final artifact verification.

Never modify the user's original source ISO. Use isolated working copy or documented safe strategy. Do not delete user files. Attempt cleanup after failures. Do not report success if output is missing/incomplete. Elevate only narrowly scoped operations where required.

Every external process needs clear lifecycle ownership, exit-code handling, cancellation/timeout and no orphan processes.

Acceptance: selected configuration is honored, source remains unchanged, failures accurately reported, temporary resources cleaned, output verified before success, critical stages tested and runtime limitations documented.
