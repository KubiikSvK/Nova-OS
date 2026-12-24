# Task 4 Report — Standardize Autopilot projects to .NET 10 LTS

## What was changed

**1. Autopilot project retargeting (`net11.0` → `net10.0`)**
All 9 projects under `development/Autopilot/src/` and `development/Autopilot/tests/`:
- `development/Autopilot/src/Nova.Autopilot.Host/Nova.Autopilot.Host.csproj`
- `development/Autopilot/src/Nova.Autopilot.Storage/Nova.Autopilot.Storage.csproj`
- `development/Autopilot/src/Nova.Platform.Contracts/Nova.Platform.Contracts.csproj`
- `development/Autopilot/src/Nova.Platform.Diagnostics/Nova.Platform.Diagnostics.csproj`
- `development/Autopilot/src/Nova.Platform.Processes/Nova.Platform.Processes.csproj`
- `development/Autopilot/src/Nova.Platform.Security/Nova.Platform.Security.csproj`
- `development/Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj`
- `development/Autopilot/tests/Nova.Platform.Processes.Tests/Nova.Platform.Processes.Tests.csproj`
- `development/Autopilot/tests/Nova.Platform.Security.Tests/Nova.Platform.Security.Tests.csproj`

**2. Created `tools/Standardization/FrameworkUpdater.cs`**
Utility class with `UpdateProject(string csprojPath)` that parses the csproj XML and sets `<TargetFramework>` to `net10.0` (or `net10.0-windows10.0.26100.0` for WinUI apps). Handles both `<TargetFramework>` (single value) and `<TargetFrameworks>` (multi-value collapsed into a single `TargetFramework`). Annotates migration with a comment.

**3. Created `tests/Standardization/FrameworkUpdaterTests.cs` + csproj**
MSTest suite (6 tests): single-target net11→net10, WinUI net11→net10-windows10.0.26100.0, multi-target collapse for both library and WinUI, argument validation (null/empty path → ArgumentException, missing file → FileNotFoundException).

**4. Supporting fixes needed to make Autopilot solution build** (pre-existing breakage surfaced by retargeting):
- `development/Autopilot/NOVA-Development-Autopilot.slnx`: removed dangling reference to non-existent `tests/Nova.Autopilot.Host.Tests/...csproj`.
- Fixed project-reference paths in all 3 test csproj files (`..\src\...` → `..\..\src\...`, correct relative path from `tests/<proj>/` to `src/`).
- Aligned `Microsoft.Data.Sqlite` package version in Storage.Tests from `9.0.0` to `9.0.23` (library version) to avoid NU1605 downgrade-as-error.
- `development/Autopilot/src/Nova.Platform.Contracts/Enums.cs`: added missing `TaskStatus.Implementing` and `TaskStatus.Ready` enum members referenced by the storage tests.

**5. Not done:** `NOVA-Development-Autopilot/` root directory left untouched (constraint #4 — requires explicit user approval).

## Build results
- `dotnet build NovaOS.slnx` — succeeded, 0 errors, 0 warnings (4 projects: Shared.Contracts, Builder, Welcome, ControlCenter).
- `dotnet build development/Autopilot/NOVA-Development-Autopilot.slnx` — succeeded, 0 errors, 0 warnings (9 projects).

## Test results
- `dotnet test tests/Standardization/FrameworkUpdaterTests.csproj` — 6 passed, 0 failed.
- `dotnet test tests/Consolidation/NovaOS.Consolidation.Tests.csproj` — 1 passed, 0 failed.
- `dotnet test tests/Builder/NovaOS.Builder.Tests/NovaOS.Builder.Tests.csproj` — 35 passed, 0 failed.
- `dotnet test development/Autopilot/tests/Nova.Autopilot.Storage.Tests/Nova.Autopilot.Storage.Tests.csproj` — 12 passed, 0 failed.

## Commit
Committed on branch `work` with message "standardize Autopilot projects to .NET 10 LTS". Only task-related files were staged; pre-existing unrelated uncommitted changes were preserved untouched.

Commit hash: 74953a7
Test summary: FrameworkUpdaterTests 6/6, Consolidation 1/1, Builder 35/35, Autopilot Storage 12/12 — all passing.

## Concerns
- The `NOVA-Development-Autopilot.slnx` referenced a non-existent `Nova.Autopilot.Host.Tests` project; removed the dangling entry so the solution builds. This was pre-existing breakage unrelated to framework retargeting but required to satisfy "build both solutions".
- `Nova.Autopilot.Storage.Tests` had wrong relative project-reference paths (`..\src\` instead of `..\..\src\`) and a package-version downgrade warning treated as error (NU1605); both fixed to allow build/test.
