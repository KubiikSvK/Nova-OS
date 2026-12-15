# Testing and Engineering Quality

## 1. Test topology

The repository contains `NovaOS.Builder.Tests`. Its project file targets `.NET 11` and links selected Builder source files directly into the test executable. The linked areas include:
- Fido provider and integrity/process abstractions;
- Windows ISO download service and DTOs;
- build pipeline/core abstractions.

This structure makes service/core tests possible without referencing the complete WinUI application. It does not automatically validate the complete Builder dependency injection graph, XAML compilation/bindings, navigation, Wizard integration or Windows runtime behavior.

## 2. Existing test coverage

The engineering/security audit dated 2026-12-13 records **35 tests passing**. Recorded coverage includes:

### Fido
- integrity match/mismatch;
- missing file and invalid/blank path handling;
- cancellation;
- oversized script behavior;
- process result handling and URL parsing.

### ISO download
- successful download;
- destination conflict;
- invalid URL;
- HTTP error;
- cancellation;
- progress reporting;
- invalid directory and filename validation;
- path traversal/rooted path/separator/invalid character rejection;
- no network request for invalid destination input.

### Build core
The test project links build-pipeline abstractions and the audit records build pipeline test coverage. Verify the current test source for exact individual scenarios before relying on any more granular claim.

**Evidence note:** the 35-test result is copied from the repository's existing audit. No test command was executed as part of this documentation change.

## 3. CI

The repository contains `.github/workflows/windows-ci.yml`. The existing engineering audit describes the workflow as restore/build/test/upload. The workflow should remain the authoritative automation definition; update this document when its jobs or supported matrix change.

## 4. Build and packaging evidence

The existing Builder project status and security audit report:
- Debug build succeeded with 0 errors and 0 warnings;
- Release build with `PublishTrimmed=false` succeeded with 0 errors and 0 warnings;
- trimmed Release encountered `NETSDK1102` in the recorded environment;
- runtime launch was blocked in that environment by `REGDB_E_CLASSNOTREG`, attributed in the audit to Windows App Runtime registration.

These are historical environment-specific results, not guarantees that the current branch builds on every machine.

## 5. Quality gates by layer

### Unit tests
- deterministic inputs and outputs;
- no real Microsoft download required;
- mock process runner and HTTP handler;
- cancellation and error paths;
- filesystem cleanup assertions;
- path traversal and conflict tests.

### Component/integration tests
- Fido script integrity against the pinned version;
- real PowerShell invocation on supported Windows;
- source inspection with representative ISO/WIM/ESD fixtures;
- DISM mount/query/unmount lifecycle;
- oscdimg invocation and output validation;
- project persistence under concurrent/failing writes.

### UI tests / manual verification
- Wizard page opens and step content renders;
- nested frame/page navigation works;
- Back/Next/Cancel behavior is correct;
- validation errors are visible and actionable;
- download is displayed in the intended right-side card;
- window resize and high-DPI layouts;
- localization in cs-CZ, en-US and sk-SK;
- no UI thread blocking during long-running operations.

### End-to-end tests
- create project;
- select local source or download official source;
- inspect source;
- select supported edition/profile;
- build ISO;
- verify manifest and hash;
- boot and install in disposable VM;
- validate Welcome first-run flow;
- validate Control Center startup and expected controls;
- verify protected Windows components remain available.

## 6. Required test additions

Prioritize:
1. project save failure and concurrent save tests;
2. Wizard state transition and rollback tests;
3. workspace creation, ownership, recovery and safe cleanup tests;
4. ESD-to-WIM export and edition discovery tests;
5. DISM failure/cancellation/forced-termination recovery tests;
6. output conflict and free-space preflight tests;
7. build artifact metadata and bootability validation;
8. first-boot MSIX provisioning integration tests.

## 7. Definition of done

A change is not complete merely because it compiles. For any change touching Windows media:
- tests must cover success and failure paths;
- the source ISO must remain unchanged;
- the build operation must leave no orphaned mounts/processes;
- logs must identify the failed stage;
- project state must remain consistent after failure;
- output verification must be meaningful;
- runtime limitations must be recorded honestly.

For UI work, build success must be supplemented by a Windows runtime check when the change affects XAML, navigation, bindings, dialogs or window behavior.
