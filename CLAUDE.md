# NØVA OS Builder – Project Instructions

## Project
- Project: NØVA OS Builder
- Purpose: Build wizard for creating customized NØVA OS Windows images (WIZ-00..WIZ-09).
- Target frameworks: net10.0-windows10.0.26100.0 (WinUI 3, Windows App SDK 2.7.2)
- Profile: UI (WinUI 3 desktop)
- Markers: MVVM (CommunityToolkit.Mvvm), DI (Microsoft.Extensions.DependencyInjection), .resw localization (en-US/cs-CZ/sk-SK)

## Architecture & Conventions
- MVVM with CommunityToolkit.Mvvm; ViewModels in `NovaOS.Builder/ViewModels/`, services in `NovaOS.Builder/Services/`.
- DI registration in `NovaOS.Builder/ViewModelLocator.cs`.
- Localization via `ILocalizationService` over `.resw` files in `NovaOS.Builder/Strings/{culture}/`.
- Internal identifiers (e.g. `Local`/`OfficialDownload`) are distinct from localized display text.
- Async I/O; propagate `CancellationToken` through long-running operations.
- No hardcoded user-facing strings.

## Protected paths
- `NovaOS.Builder/Documentation/Vision/` — never read, edit, move, rename, delete, or regenerate.

## Git safety
- Never commit or push without explicit authorization.
- Never `git add -A` blindly; stage only intended files.
- Never reset, clean, checkout, or revert user changes.
- Preserve all existing uncommitted changes.

## Verification
- Build: `dotnet build NovaOS.Builder/NovaOS.Builder.csproj`
- Tests: `dotnet test NovaOS.Builder.Tests`
- Report exact commands and results; never claim checks ran when they did not.

## Skill routing (installed plugins)
Installed plugins: `fullstack-dev-skills` (Jeffallan), `audit-context-building`, `differential-review`, `agentic-actions-auditor` (Trail of Bits).

Use these where applicable:
- `dotnet-core-expert` – .NET 10 / Windows App SDK.
- `csharp-developer` – C# best practices.
- `architecture-designer` – MVVM, DI, separation of concerns.
- `feature-forge` – feature scoping/planning.
- `test-master` – unit/integration test design.
- `secure-code-guardian` / `security-reviewer` – input/process/network/file safety.
- `code-reviewer` – independent diff review.
- `devops-engineer` – CI/CD and build pipelines.
- `debugging-wizard` – root-cause analysis.
- `audit-context-building`, `differential-review`, `agentic-actions-auditor` – security/CI audits.

Note: The following skills referenced in prior requests are NOT installed and must not be assumed available: `dotnet-code-review`, `csharp-best-practices`, `clean-architecture`, `solid-principles`, `design-patterns`, `async-concurrency`, `security-audit`, `performance-review`, `testing-quality`, `dependency-audit`, `dotnet-diagnostics`. Use the installed equivalents above instead.

## Review requests
For review requests, use `code-reviewer` (Jeffallan) and load both references. Do not invent Rule IDs. If a reference is unavailable, state that review is limited to general engineering concerns. Report exact build/test commands and results.

## Skill routing and coordination
- Start with the narrowest skill whose purpose and activation conditions match the requested deliverable. A keyword alone is not a reason to activate a skill.
- Use multiple skills only when the prompt contains distinct responsibilities; assign each skill one deliverable and consolidate overlapping findings once.
- Respect explicit user scope and skill requests. If no skill clearly owns the task, answer normally or ask a focused question.
- Report exact build/test commands and results; never claim checks ran when they did not.
