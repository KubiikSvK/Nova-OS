# NØVA OS – Development Workflow

## Purpose
Standardized, reviewable, AI-assisted development process for NØVA OS components (Builder, ControlCenter, Welcome, Shared Contracts). Aligned with `NovaOS.Builder/Documentation/NovaOS-Wizard-Specifications/Documentation/Development/AI-Agent-Protocol.md`.

## Primary skills (Jeffallan Fullstack Dev Skills plugin)
- `dotnet-core-expert` – .NET 10 / Windows App SDK guidance.
- `csharp-developer` – C# best practices.
- `architecture-designer` – MVVM, DI, separation of concerns.
- `feature-forge` – feature scoping and planning.
- `test-master` – unit/integration test design.
- `secure-code-guardian` – input/process/network/file safety.
- `security-reviewer` – vulnerability review.
- `code-reviewer` – independent diff review.
- `devops-engineer` – CI/CD and build pipelines.
- `debugging-wizard` – root-cause analysis.

## Stages

### Stage A – Analysis
- Understand requested feature/bug.
- Inspect existing implementation.
- Identify dependencies and affected components.
- Identify architectural and compatibility risks.
- Produce implementation plan.

### Stage B – Architecture Review
- Check MVVM compliance.
- Check DI registration.
- Check separation of responsibilities.
- Check consistency with existing conventions.
- Avoid unnecessary abstractions/dependencies.

### Stage C – Implementation
- Implement approved solution.
- Preserve existing UI design and behavior.
- Keep changes focused.
- Follow C#/.NET best practices.

### Stage D – Testing
- Add/update unit tests.
- Test error handling and edge cases.
- Verify cancellation and async behavior.
- Never claim tests passed without running them.

### Stage E – Security Review
- Inspect input validation.
- Inspect file/process operations.
- Inspect network operations.
- Inspect secrets/configuration.
- Identify unsafe defaults/vulnerabilities.

### Stage F – Independent Code Review
- Review actual Git diff.
- Look for regressions, missing tests, incorrect assumptions.
- Do not auto-approve.

### Stage G – Verification
Run:
```
dotnet restore
dotnet build NovaOS.Builder/NovaOS.Builder.csproj
dotnet test NovaOS.Builder.Tests
```
Report actual results.

## Rules
- No automatic commit or push.
- No modification of main branch without approval.
- No unnecessary dependencies.
- No UI redesign.
- No destructive commands.
- No invented test results.
- No skipped review stages.
- Ask approval before major architectural changes.

## Git safety
- Never `git add -A` blindly.
- Never reset/clean/checkout/revert user changes.
- Preserve all uncommitted changes.
- Never touch `NovaOS.Builder/Documentation/Vision/`.

## Fido.ps1 integrity verification

Pinned upstream commit: `266084e3765ab8bf96767bd55c51b0ee70934551` (pbatard/Fido v1.72).

Trusted hash provenance:
- Upstream CRLF SHA-256 (canonical upstream file): `ceedef02aca0135fcd98f481d1c386e467432f2973bbbade093205c380330da5`
- Local LF SHA-256 (bundled file, `.gitattributes` enforces `*.ps1 text eol=lf`): `89a26b4a8be2721e610ba3f563ec44024e6cf7975938ee5b61d624d2bfbf4643`

The two hashes differ **only because of line endings** (upstream ships CRLF, the bundle is LF). The file content is byte-identical after LF normalization. The pinned `PinnedFidoSha256` constant therefore protects the LF-normalized content, and `.gitattributes` guarantees LF on every platform checkout so the hash stays reproducible.

Best-effort filesystem integrity verification:
- `DefaultFidoIntegrityVerifier` computes SHA-256 of the file at the configured path and compares it to the pinned hash before Fido is allowed to run.
- This is **best-effort**, not a tamper-proof guarantee: a TOCTOU race exists between `VerifyAsync` and `Process.Start` (the file could be replaced in that window). Mitigation is the hash itself (an attacker would need a colliding SHA-256), not a signature. For a stronger guarantee, ship Fido.ps1 as an embedded resource or signed script.

## Definition of Done
- All in-scope requirements implemented or explicitly blocked.
- Acceptance criteria backed by evidence.
- Affected projects build.
- Relevant tests pass.
- Changed code and complete diff inspected.
- Review findings resolved or disclosed.
- User-facing strings localized.
- Documentation reflects actual behavior.
- `git diff --check` passes.
- Git status and diff summary reported.
