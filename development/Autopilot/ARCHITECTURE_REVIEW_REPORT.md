# NØVA OS Autopilot MISSION 3.1 — Architecture Review Report

READ-ONLY analysis. No source files were modified. Redaction boundary and path-validation design review.

## 1. Redaction Boundary Analysis

### Where should redaction occur?

The `ILogger` interface (line 4–6) states: "Implementations must redact secrets before persisting or emitting log events." The `LogEvent` struct serves as the data carrier between the construction site and the logger implementation.

Three possible redaction placement strategies:

#### Option A — Constructor-time redaction
- Redact inside `LogEvent` constructor when `properties` are provided
- All downstream consumers automatically get redacted properties
- **Trade-off:** `LogEvent` is a `readonly record struct`; redacting in the constructor means original unredacted values are lost before the logger even sees them. If a future consumer needs raw data for internal diagnostics, this would be a breaking change. However, the documented contract says properties are "Redacted, safe properties" — so constructor-time redaction aligns with the contract.

#### Option B — Logger-time redaction
- Each `ILogger` implementation responsible for calling `Redactor.Redact()` before persisting/emitting
- Matches the ILogger contract wording "Implementations must redact"
- **Trade-off:** As demonstrated by ConsoleLogger and InMemoryLogger, implementers frequently forget. This is a human/organizational failure, not a design flaw per se, but it means the contract is not enforced by the type system.

#### Option C — Defense in depth: both constructor AND logger
- Redact in constructor so properties are always redacted at the data level
- Redact again in loggers as belt-and-suspenders defense
- **Trade-off:** Slightly more code, but maximum safety. If someone constructs a LogEvent bypassing the constructor (via reflection or otherwise), the logger still catches it.

### Recommended approach
For this mission's scope (minimal fixes, no core engine redesign), **Option A (constructor-time redaction) as the primary fix**, with the logger fixes as secondary hardening. The constructor is the single enforcement point that guarantees all consumers see redacted properties regardless of which logger they use. This is the smallest change that closes the gap without requiring every logger implementer to remember to redact.

## 2. Minimal Change Recommendation

### Option A (minimal) — Fix loggers only
- **ConsoleLogger.Log()**: Call `Redactor.Redact()` on `@event.Properties` before building the console line
- **InMemoryLogger.Log()**: Call `Redactor.Redact()` on `@event.Properties` before `_events.Add(@event)`
- Leave `LogEvent` constructor as-is
- **Pros:** Smallest change, touches only the two logger implementations that were found missing redaction
- **Cons:** If a new logger is added without redaction, the gap reappears

### Option B (defense in depth) — Also fix LogEvent constructor
- Additionally: replace `properties ?? Redactor.Redact(null)` with `Redactor.Redact(properties)` in `LogEvent` constructor
- This ensures provided dictionaries are always redacted, regardless of which logger consumes them
- **Pros:** Single enforcement point; all current and future consumers benefit
- **Cons:** Behavior change for any code that relies on receiving the original (unredacted) property dictionary through LogEvent; LogEvent is used widely and changing its contract could have ripple effects

### Recommendation: **Option A as minimal fix**, with Option B as a hardening secondary step after the logger fixes are verified.

The rationale: ConsoleLogger and InMemoryLogger are the two implementations that violate the ILogger contract. Fixing them directly is the lowest-risk change. Fixing the LogEvent constructor is a broader change that should be evaluated separately with full impact analysis. For this mission, close the two logger gaps first, then assess whether the constructor fix is needed.

## 3. WindowsPathValidator Boundary Analysis

### The problem
`WindowsPathValidator.Validate()` (lines 42–72) delegates containment and traversal checks entirely to callers:

- **InputValidator.cs** line 56: `Path.IsPathFullyQualified(request.WorkspacePath)` — absolute-path check before calling `_pathValidator.Validate()`
- **SkillWorkflow.cs** lines 394–408: absolute check, `".."` rejection, `Directory.Exists`, then `Path.GetFullPath` normalization — none inside the validator itself

The validator's `IsContained()` method (lines 93–102) uses `StartsWith` prefix check after `GetFullPathName` resolution, but:

1. It does not reject `".."` segments in the candidate path
2. It does not require the candidate path to be absolute/fully-qualified
3. `GetFullPathName` (lines 74–91) resolves relative paths against the current directory and normalizes `".."` segments

A relative path like `..\..\secrets` could resolve canonically via `GetFullPathName`, and if the resolved path happens to fall under the workspace root prefix, it would pass the `IsContained` check — even though the original intent was to escape the workspace.

### Recommendation
**Add explicit `".."` segment rejection and absolute-path requirement inside `Validate()`** as defense in depth. This does not replace the caller-side checks (InputValidator and SkillWorkflow already do them), but ensures the validator is self-protecting regardless of caller.

Specific changes to `WindowsPathValidator.Validate()`:
1. At the top of `Validate()`, after the null/whitespace check, add: `if (!Path.IsPathFullyQualified(candidatePath)) return PathContainmentResult.DeniedResult(ErrorCodes.InvalidArgument, "Candidate path must be absolute/fully-qualified.");`
2. Check for `".."` segments in the candidate path (or in the resolved path after `GetFullPathName`) and reject if found.

This is a minimal, targeted change using existing `Path` APIs. No new dependencies, no new abstractions.

## 4. Scope Discipline

**No core engine redesign or rewrite is authorized.** Changes are strictly minimal and targeted:

- **ConsoleLogger redaction fix**: call `Redactor.Redact()` in `Log()` before writing to stdout
- **InMemoryLogger redaction fix**: call `Redactor.Redact()` in `Log()` before storing events
- **WindowsPathValidator enforcement**: add absolute-path and `".."` rejection inside `Validate()`
- **Test reconciliation**: inventory the test count and close the zero-coverage gap for diagnostic components

**Do not touch:**
- SkillWorkflow state machine (Draft→...→Completed transitions)
- TaskService lifecycle
- Process runner logic
- ISafeProcessRunner execution flow
- ISkillWorkflow interface or implementations
- Any existing test logic or test projects

All changes use existing APIs (`Redactor`, `Path`, `Directory`) and preserve the current code structure.

---
End of report. No source files were modified.