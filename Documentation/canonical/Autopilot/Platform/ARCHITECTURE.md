# NØVA Platform Layer — Architecture

**Document ID:** NOVA-PLATFORM-ARCH-001  
**Status:** Proposed platform architecture  
**Version:** 1.0

## 1. Purpose

NØVA Platform Layer is the shared technical foundation for NØVA applications. It provides stable, reusable building blocks for configuration, diagnostics, contracts, security primitives, process execution, persistence conventions and application lifecycle.

It is not a monolithic service that every application must call. It is a set of small libraries and optional host services with explicit ownership and versioning.

## 2. Platform principles

1. Reuse only capabilities with at least two real consumers or a clear cross-product invariant.
2. Keep libraries small and dependency-light.
3. Platform code must not know about Builder, Welcome, Control Center or Development Autopilot domain types.
4. Product applications own their domain models and workflows.
5. Platform contracts are versioned and backward compatibility is deliberate.
6. No global mutable singleton state shared across unrelated applications.
7. Secrets are never part of ordinary configuration files.
8. Diagnostics are structured, redacted and correlation-aware.
9. Platform components must be testable without the full NØVA application suite.
10. Avoid introducing a network service or microservice architecture without a demonstrated need.

## 3. Logical capability areas

### 3.1 Shared Contracts

Purpose:
- common result/error envelopes;
- operation status and progress contracts;
- correlation and diagnostic identifiers;
- versioned integration DTOs;
- capability and health descriptors.

Rules:
- Contracts are immutable records where practical.
- Do not share EF entities, UI view models or internal domain aggregates.
- Avoid a giant `Common` namespace.
- Version external/persisted contracts explicitly.
- Existing `NovaOS.Shared.Contracts` must be inspected before creating a competing package. Reuse, extend or deliberately bridge it; do not silently fork it.

### 3.2 Configuration

Purpose:
- layered application configuration;
- schema validation;
- defaults and migrations;
- configuration source metadata;
- safe reload for non-secret settings.

Suggested precedence:
1. built-in defaults;
2. machine-level NØVA settings;
3. application settings;
4. project/workspace settings;
5. explicit command-line overrides.

Secrets are references to OS-protected storage, never inline values.

### 3.3 Diagnostics and Observability

Purpose:
- structured logs;
- correlation IDs;
- operation scopes;
- health checks;
- redaction;
- support bundles.

Minimum event fields:
- UTC timestamp;
- application and component;
- version;
- severity;
- event name;
- correlation ID;
- operation ID;
- safe properties.

No secrets, authorization headers or full environment dumps.

### 3.4 Security

Purpose:
- secret-store abstraction;
- path containment validation;
- policy decision contracts;
- safe process launch options;
- redaction;
- integrity metadata.

Security libraries provide mechanisms, not product authorization decisions. Each application owns its policy.

### 3.5 Process Execution

Purpose:
- safe child-process lifecycle;
- argument-list handling;
- async stdout/stderr;
- timeout and cancellation;
- process-tree termination;
- structured process result.

Do not provide a generic `RunAnyCommand(string)` convenience API. Callers must provide executable, argument list, working directory, environment allowlist and execution policy.

### 3.6 Persistence conventions

Purpose:
- migration conventions;
- transaction and repository abstractions only where useful;
- backup/restore conventions;
- atomic file-write helper.

Do not force every application into one shared database. Each application owns its database and schema unless a real cross-application data service is later approved.

### 3.7 Application lifecycle

Purpose:
- startup diagnostics;
- graceful shutdown;
- cancellation coordination;
- single-instance behavior where required;
- version/build metadata.

Keep platform lifecycle independent from WinUI. UI-specific adapters may be supplied separately.

### 3.8 AI integration boundary

NØVA Platform may define provider-neutral AI connectivity contracts in the future, but the initial Autopilot must use its existing Claude Code and Codex CLI configurations.

Do not make every NØVA application depend on FreeLLMAPI. AI access is an optional capability, not a foundational requirement for Builder, Welcome or Control Center.

If a future shared AI gateway adapter is justified, it must:
- use a documented FreeLLMAPI interface;
- avoid hard-coded model names;
- keep secrets in OS-protected storage;
- expose health separately from model capability;
- not pretend CLI agent semantics are equivalent to raw chat completions.

## 4. Proposed solution structure

Start as a modular solution, not a collection of independently deployed services:

```text
Nova.Platform/
├── src/
│   ├── Nova.Platform.Contracts/
│   ├── Nova.Platform.Configuration/
│   ├── Nova.Platform.Diagnostics/
│   ├── Nova.Platform.Security/
│   ├── Nova.Platform.Processes/
│   ├── Nova.Platform.Storage/
│   └── Nova.Platform.Hosting/
├── tests/
│   ├── Nova.Platform.Contracts.Tests/
│   ├── Nova.Platform.Configuration.Tests/
│   ├── Nova.Platform.Diagnostics.Tests/
│   ├── Nova.Platform.Security.Tests/
│   └── Nova.Platform.Processes.Tests/
└── Documentation/
    ├── ARCHITECTURE.md
    ├── API_COMPATIBILITY.md
    └── ADR/
```

This is a logical target, not a requirement to create every project in the first commit. Implement only modules needed by the first real consumer.

## 5. Repository and packaging strategy

Recommended initial strategy:
- Keep Autopilot and its first required platform abstractions in one repository/solution.
- Use separate projects/namespaces and strict dependency direction.
- Do not create a separate Platform NuGet feed or package publishing pipeline in MVP.
- Once a second NØVA application consumes stable platform APIs, extract the platform projects into a dedicated `NOVA-Platform` repository or versioned internal package.
- Keep existing `NovaOS.Shared.Contracts` as the authoritative NØVA OS contract project until inspection proves a migration is needed.

This avoids premature repository and release-management overhead while preserving a clean extraction path.

## 6. Compatibility and versioning

- Use semantic versioning for independently distributed packages.
- Use explicit schema versions for persisted data and cross-process messages.
- Additive changes are preferred.
- Breaking changes require an ADR, migration notes and coordinated consumer updates.
- Do not expose implementation classes as public contracts by accident.
- Do not bind contracts to a specific UI framework or database provider.

## 7. What belongs in Platform vs product

| Capability | Platform | Product/application |
|---|---|---|
| Structured logging primitives | Yes | Event meaning and UX |
| Secret-store abstraction | Yes | Which secret is needed |
| Safe process runner | Yes | Which command is allowed |
| Path containment helper | Yes | Workspace roots and policy |
| Task lifecycle | No | Autopilot |
| Agent roles and review policy | No | Autopilot |
| Windows ISO servicing workflow | No | Builder |
| First-run wizard | No | Welcome |
| Runtime tuning profiles | No | Control Center |
| Shared DTO conventions | Yes | Product-specific DTOs |
| FreeLLMAPI model policy | No | Autopilot / optional AI consumer |

## 8. Integration with NØVA OS

The Platform Layer must not become a dependency that destabilizes the existing Builder.

Integration sequence:
1. Inspect current `NovaOS.Shared.Contracts`, logging, configuration, process and storage code.
2. Identify genuine duplication and stable abstractions.
3. Create an architecture decision record for each proposed extraction.
4. Introduce platform projects in the Autopilot solution first.
5. Add adapters or compatibility bridges for existing NØVA OS projects only when a concrete use case exists.
6. Migrate one consumer at a time with tests.
7. Keep Builder behavior unchanged during infrastructure extraction unless a separately approved task explicitly changes it.

## 9. Platform roadmap

**P0 — foundations used by Autopilot**
- Contracts primitives.
- Structured diagnostics and redaction.
- Safe process execution.
- Path containment.
- Configuration validation.
- Secret-store abstraction.

**P1 — second consumer**
- Reuse stable diagnostics/configuration/process capabilities in another NØVA app.
- Decide whether `NovaOS.Shared.Contracts` is reused or bridged.

**P2 — distribution**
- Extract stable libraries into a dedicated repository/package if justified.
- Add compatibility tests and release automation.

**P3 — optional shared services**
- Consider machine-level NØVA configuration or update service only if multiple applications need it.
- Do not introduce a background Windows service by default.
