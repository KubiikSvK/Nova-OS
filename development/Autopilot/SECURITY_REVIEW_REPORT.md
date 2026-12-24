# NØVA OS Autopilot MISSION 3.1 — Security Closure Review

READ-ONLY review. No source files were modified. Findings cover secret redaction and path-validation security in the Autopilot diagnostics and security layers.

## Scope

Reviewed files (absolute paths):
- `C:\Users\jvane\Projekty\NOVA-OS\development\Autopilot\src\Nova.Autopilot.Host\ConsoleLogger.cs`
- `C:\Users\jvane\Projekty\NOVA-OS\development\Autopilot\src\Nova.Autopilot.Host\InputValidator.cs`
- `C:\Users\jvane\Projekty\NOVA-OS\development\Autopilot\src\Nova.Autopilot.Host\SkillWorkflow.cs`
- `C:\Users\jvane\Projekty\NOVA-OS\development\Autopilot\src\Nova.Platform.Diagnostics\Redactor.cs`
- `C:\Users\jvane\Projekty\NOVA-OS\development\Autopilot\src\Nova.Platform.Diagnostics\LogEvent.cs`
- `C:\Users\jvane\Projekty\NOVA-OS\development\Autopilot\src\Nova.Platform.Diagnostics\InMemoryLogger.cs`
- `C:\Users\jvane\Projekty\NOVA-OS\development\Autopilot\src\Nova.Platform.Diagnostics\ILogger.cs`
- `C:\Users\jvane\Projekty\NOVA-OS\development\Autopilot\src\Nova.Platform.Security\WindowsPathValidator.cs`

All findings below are **pre-existing** conditions in the codebase; none were introduced by this review.

---

## Finding 1 — ConsoleLogger redaction gap

**File:** `src\Nova.Autopilot.Host\ConsoleLogger.cs`  
**Lines:** 38–40 (emission), 48 (stdout write)  
**Doc claim contradicted:** XML doc, lines 8–9 ("All property values are redacted by Redactor before storage in the event.")

**Defect:** `Log()` builds the console line directly from `@event.Properties` via
`@event.Properties.Select(kv => $"{kv.Key}={kv.Value}")` and writes it to `Console.WriteLine` with **no call to `Redactor.Redact()`**. Secrets pass straight to stdout.

**Concrete security impact:** Any caller that constructs a `LogEvent` whose properties contain secret-valued keys (e.g. `password=`, `token=`, `connectionString=`, `apikey=`) emits those secrets in plaintext to console logs. Callers already exist in `SkillWorkflow.cs` (e.g. lines 95–108, 151–159, 173–187, 299–318, 355–364) that log properties such as `taskId`, `skill`, `decision`, `reason`, `exitCode`, `timedOut`, `attemptId`, `bundleId`, `errorCode` — none currently secret-valued, but the code path permits future secret-valued properties to leak.

**Interface contract violation:** `ILogger` docs (`src\Nova.Platform.Diagnostics\ILogger.cs`, lines 4–6) state: "Implementations must redact secrets before persisting or emitting log events." `ConsoleLogger` violates that contract.

**Pre-existing:** Yes.

---

## Finding 2 — LogEvent redaction gap

**File:** `src\Nova.Platform.Diagnostics\LogEvent.cs`  
**Line:** 45  
**Doc claim contradicted:** XML doc, line 16 (`<param name="Properties">Redacted, safe properties.</param>`)

**Defect:** The convenience constructor resolves `properties ?? Redactor.Redact(null)`. When `properties` is **null**, it redacts (producing an empty dictionary). When properties are **provided**, they pass through unredacted — `Redactor` is never invoked on the supplied dictionary.

**Concrete security impact:** Callers who pass a non-null `properties` dictionary containing secrets get those secrets stored verbatim in the `LogEvent`, and every logger downstream (`ConsoleLogger`, `InMemoryLogger`, plus any future implementation) receives unredacted data.

**Pre-existing:** Yes.

---

## Finding 3 — InMemoryLogger redaction gap

**File:** `src\Nova.Platform.Diagnostics\InMemoryLogger.cs`  
**Line:** 45 (`_events.Add(@event);`)  
**Doc claim contradicted:** XML doc, lines 6–7 ("All properties are redacted via Redactor before storage.")

**Defect:** `Log()` stores `@event` as-is with **no call to `Redactor.Redact()`**.

**Concrete security impact:** Tests and any production/diagnostics use of `InMemoryLogger` capture unredacted secrets in its in-memory event list. Because `InMemoryLogger` is explicitly documented "useful for testing", test fixtures and assertions can inadvertently retain secrets in memory and in test output.

**Pre-existing:** Yes.

---

## Finding 4 — WindowsPathValidator design gap (fail-open delegation to callers)

**File:** `src\Nova.Platform.Security\WindowsPathValidator.cs`  
**Lines:** 42–72 (`Validate()`)  
**Defect:** `Validate()` does **not** explicitly reject `".."` traversal segments and does **not** require the candidate path to be absolute/fully-qualified. `GetFullPathName` (lines 74–91) resolves relative paths against the current directory and normalizes `".."` segments, so a relative path such as `..\..\secrets` resolves canonically and then passes the `IsContained` prefix check only if it happens to fall under the workspace root. The containment checks are delegated entirely to callers:
- `InputValidator.cs` line 56: `Path.IsPathFullyQualified(request.WorkspacePath)` (absolute-path check) before `_pathValidator.Validate`.
- `SkillWorkflow.cs` lines 394–408: absolute check, `".."` rejection, `Directory.Exists`, then `Path.GetFullPath` normalization — none inside `WindowsPathValidator`.

**Concrete security impact:** Any future caller that invokes `WindowsPathValidator.Validate()` directly (bypassing the caller-side checks) with a relative path containing `".."` segments could escape the workspace boundary. The validator should enforce its own invariants (fail-closed) rather than trusting callers.

**Pre-existing:** Yes.

---

## Recommendations (minimal, targeted fixes)

**(A) ConsoleLogger.Log()** — Call `Redactor.Redact()` on `@event.Properties` before building the console line, so secrets are replaced with `[REDACTED]` before `Console.WriteLine`.

**(B) LogEvent constructor** — Redact provided properties too: replace `properties ?? Redactor.Redact(null)` with `Redactor.Redact(properties)` (which already handles null/empty by returning an empty dictionary).

**(C) InMemoryLogger.Log()** — Redact `@event.Properties` via `Redactor.Redact()` before storing the event, or store a redacted copy of the `LogEvent`.

**(D) WindowsPathValidator.Validate()** — Explicitly reject `".."` segments and require an absolute/fully-qualified candidate path (e.g. `Path.IsPathFullyQualified`) at the start of `Validate()`, so the validator is self-protecting regardless of caller.

No new dependencies, new abstractions, or rule IDs are needed; all fixes use the existing `Redactor` and `Path`/`Directory` APIs.

---

## Risk-level summary

| # | Gap | Risk |
|---|-----|------|
| 1 | ConsoleLogger emits properties verbatim, no redaction | **High** — secrets reach stdout logs unredacted; violates the `ILogger` contract |
| 2 | LogEvent constructor only redacts null properties | **Medium** — provided property dictionaries pass through unredacted to all loggers |
| 3 | InMemoryLogger stores events unredacted | **Medium** — tests/diagnostics capture secrets in memory and test output |
| 4 | WindowsPathValidator delegates `".."` and absolute-path checks to callers | **Medium** — fail-open design; a future direct caller could escape the workspace boundary |

**Overall:** **Medium** risk, with one High-severity redaction gap (console stdout leakage). No rule IDs invented; all file paths are exact and verified against the repository.