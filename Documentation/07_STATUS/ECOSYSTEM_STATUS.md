# Ecosystem status — documentation baseline

**Evidence cutoff:** supplied documentation archive; not a fresh code audit.  
**Overall status:** partial / unverified.

## Builder

The supplied docs describe a .NET 10 WinUI 3 application with MVVM, localization (cs-CZ/en-US/sk-SK), theme assets, profile selection/persistence, Fido integration and Windows image inspection/build-related services. They also document unresolved runtime verification, placeholder UI, and conflicting claims about the ISO pipeline. See `04_PROJECTS/BUILDER/PROJECT_STATUS.md` and `DOCUMENTATION_REVIEW_FINDINGS.md`.

## Control Center

The supplied docs contain a project architecture, status, roadmap and known issues. They include inconsistencies and stale implementation claims; treat all status as unverified until reconciled with source. See `04_PROJECTS/CONTROL_CENTER/`.

## Welcome

The supplied docs describe a WinUI 3/.NET 10 application sharing contracts and service concepts with the other apps, but also identify placeholder pages/services and static dashboard data. Some statements conflict with the Builder and Control Center documentation. See `04_PROJECTS/WELCOME/`.

## Shared Contracts

The supplied documentation identifies shared Windows source model types. Actual consumers and project references must be confirmed from `.csproj` files.

## Completion criteria for a trustworthy status report

- Inspect current branch/commit and working tree.
- Inspect every `.slnx` and `.csproj`.
- Verify project references, DI registrations, endpoints, persistence, process operations and feature flags.
- Run current builds and tests; do not reuse old `--no-build` results as source verification.
- Map every status claim to a source file, test or CI run and date.
