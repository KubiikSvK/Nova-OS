# Security Baseline

## Cross-product principles

-   Least privilege.
-   Secure defaults and fail-closed policy.
-   Explicit consent for impactful operations.
-   No secrets in source control, prompts, logs or UI output.
-   Validate paths, inputs, manifests and external process arguments.
-   Treat downloaded content, skills, agent output and repository files
    as untrusted.
-   Preserve audit evidence.
-   Do not weaken Windows security controls as an optimization shortcut.

## Builder

-   Accept only supported source formats.
-   Verify provenance where possible.
-   Separate calculated hashes from trusted integrity verification.
-   Validate source and output paths.
-   Use supported DISM/ADK tools.
-   Protect user data and avoid unsafe cleanup.
-   Never patch protected Windows binaries for branding.

## Welcome and Control Center

-   Elevate only when required.
-   Show publisher and source for installers.
-   Require consent for optional software or system changes.
-   Log changes and support safe rollback where possible.
-   Avoid opaque registry/service changes.

## Autopilot

-   Secure environment allowlists.
-   Secret redaction.
-   Workspace isolation and path validation.
-   Bounded retries and execution timeouts.
-   Process cancellation and durable state.
-   Skill parser hardening, traversal and symlink defenses.
-   Provider policy enforcement; no silent paid fallback.
-   Human approval for commit, push, merge, publishing and destructive
    operations.

## Platform

Security primitives must be independently tested and must not depend on
product prompts for enforcement.

## Threat modeling

Each product must maintain: - Assets and trust boundaries. - Threat
actors and abuse cases. - Attack surface inventory. - Mitigations and
residual risk. - Security test cases. - Incident and vulnerability
response process.
