# Technology stack inventory

**Status: documentation-derived inventory; current versions and project usage require repository verification.**

| Technology | Documented use | Notes |
|---|---|---|
| C# / .NET 10 | Application target | Supplied project docs cite .NET 10; verify each `.csproj` and installed SDK. |
| WinUI 3 | Windows desktop UI | Windows App SDK cited as 2.7.2 in project docs. |
| Windows App SDK | WinUI runtime/tooling | Version in docs may be stale. |
| CommunityToolkit.Mvvm | MVVM/source generators | Version 8.4.2 cited. |
| Microsoft.Extensions.DependencyInjection | Dependency injection | Version 11.0.1 cited in Welcome README; verify consistency across apps. |
| System.Text.Json source generation | JSON persistence | JSON contexts described in project architecture docs. |
| Fido (pbatard/Fido) | Windows release/download resolution | Pinned commit and integrity details are recorded in security/workflow source documents; revalidate before release. |
| PowerShell / DISM / Mount-DiskImage / robocopy / oscdimg | Windows image inspection/build pipeline | The supplied documents conflict on whether the pipeline is implemented, disabled or merely not runtime-verified. See review findings. |
| MSTest / Moq | Tests | Versions in the dated audit are historical; verify current package graph. |
| Exo 2 | Branding typography | OFL notice is referenced in project docs. |

## Rules for technology documentation

Record package versions from project files, not memory. Record runtime/SDK prerequisites separately from NuGet dependencies. Distinguish tools required for development from tools shipped to end users. Include licensing and provenance for bundled third-party components.
