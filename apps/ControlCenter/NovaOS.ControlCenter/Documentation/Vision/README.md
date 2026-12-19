# NØVA OS — Documentation Hub

This folder contains the three coordinated, authoritative technical/product references for the NØVA ecosystem.

| Document | Responsibility |
|---|---|
| `NOVA_OS_BUILDER.md` | Creates the customized Windows installation source: downloads/inspects Windows, applies offline configuration and branding, packages Welcome and Control Center, builds ISO/USB and prepares deployment. |
| `NOVA_WELCOME.md` | Runs after Windows Setup/OOBE at the first user session. Guides first-run setup, completes supported post-install tasks, detects hardware, coordinates driver/application setup and hands the user over to Control Center. |
| `NOVA_CONTROL_CENTER.md` | Long-term management application for the installed Windows system: applications, drivers, updates, configuration, monitoring, maintenance and integrity. |

## How to use these documents

1. Read this file first.
2. Read the Builder reference for the overall image creation and installation lifecycle.
3. Read the Welcome reference for first boot and first-run responsibilities.
4. Read the Control Center reference for ongoing system management.
5. Use the shared architecture and contracts described in each document to keep the three applications consistent.

The documents are product and technical design references. They deliberately distinguish:
- **DECIDED** — a product requirement already established.
- **RECOMMENDED** — a technical direction recommended for implementation.
- **TO VALIDATE** — requires a prototype, compatibility test, legal review or further research.
- **FUTURE** — planned, not part of the current implementation phase.

Do not mistake a planned capability for an implemented feature. Before changing an existing codebase, inspect the actual source, package versions, installed skills and current Graphify graph.

## Ecosystem lifecycle

```text
NØVA OS Builder (on technician/creator PC)
  ├─ obtains genuine Windows source from Microsoft or local ISO
  ├─ inspects and validates source
  ├─ resolves NØVA profile and user overrides
  ├─ customizes offline Windows image
  ├─ embeds/provisions NØVA Welcome and NØVA Control Center
  ├─ applies supported installation branding and setup configuration
  ├─ builds and validates customized ISO
  └─ creates bootable USB / prepares deployment
                 |
                 v
Windows Setup + OOBE (on target PC)
  ├─ installs Windows image
  ├─ applies answer-file configuration in supported setup passes
  └─ completes OOBE before normal user desktop
                 |
                 v
NØVA Welcome (first user session)
  ├─ detects hardware and installation context
  ├─ applies remaining first-run configuration
  ├─ installs/updates supported drivers and applications
  ├─ explains and obtains consent for consequential changes
  ├─ records completed tasks
  └─ hands off to NØVA Control Center
                 |
                 v
NØVA Control Center (ongoing)
  ├─ application and driver management
  ├─ Windows update and maintenance visibility
  ├─ profile settings and optimization controls
  ├─ health, telemetry and integrity status
  └─ safe, reversible maintenance workflows
```

## Global product rules

- NØVA is based on genuine Microsoft Windows media. It is not a new OS kernel or an unofficial Windows fork.
- The Builder is the image creation and deployment tool. Welcome is the first-run orchestrator. Control Center is the ongoing management application.
- Apply changes offline when they are supported and appropriate. Do not force runtime-only tasks into the ISO.
- Windows Defender, Firewall, Windows Update, servicing, recovery and core security components remain protected defaults.
- Never claim a change, detection, validation or installation succeeded unless it was verified.
- Never silently delete the user's original ISO, completed builds, project data or user files.
- Never format a USB or target disk without explicit, informed confirmation.
- Keep Host PC and Target PC distinct.
- All user-facing content must support `cs-CZ` (default), `sk-SK` and `en-US` (fallback).
- Use Graphify according to its installed skill instructions; Graphify complements source inspection and tests, it does not replace them.
- No automatic Git commit or push. The user performs repository operations.

## Technology baseline and shared conventions

The Builder's existing baseline is C# / .NET 10 / WinUI 3 / Windows App SDK / XAML / MVVM / dependency injection / CommunityToolkit.Mvvm. Welcome and Control Center are recommended to share this stack and reusable libraries, subject to packaging and deployment prototypes.

Recommended shared engineering conventions:
- C# with nullable reference types and analyzers enabled.
- MVVM for UI state; services for OS operations.
- `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Hosting` for composition/lifetime where appropriate.
- `System.Text.Json` for versioned configuration and manifests.
- SQLite (`Microsoft.Data.Sqlite`) for durable local history/state where relational queries are useful; JSON for portable project/profile manifests.
- `HttpClientFactory` for network access; explicit timeouts, cancellation, retry only for transient failures, and bounded concurrency.
- Structured logging (Serilog is a candidate) with log rotation, privacy filtering and correlation IDs.
- Windows APIs and documented Microsoft deployment tooling for privileged/system operations.
- Avoid introducing libraries until a concrete need, license, maintenance state, architecture support and packaging implications are checked.

## Status vocabulary

Use these exact meanings in planning and implementation notes:
- **Implemented:** present in source and verified in a running/tested build.
- **Partially implemented:** some paths exist, but required behavior or validation is missing.
- **Planned:** agreed product requirement, not yet implemented.
- **Prototype:** experimental implementation not yet accepted as production architecture.
- **To validate:** technically or legally unresolved.
- **Out of scope:** deliberately not part of this component.

## Research and official references

- [WinUI 3](https://learn.microsoft.com/windows/apps/winui) — native Windows UI framework.
- [Windows App SDK](https://learn.microsoft.com/windows/apps/windows-app-sdk/) — Windows desktop application APIs.
- [Windows ADK](https://learn.microsoft.com/windows-hardware/get-started/adk-install) — deployment tools and WinPE add-on.
- [DISM offline image servicing](https://learn.microsoft.com/windows-hardware/manufacture/desktop/add-or-remove-packages-offline-using-dism?view=windows-11).
- [Offline Windows drivers](https://learn.microsoft.com/windows-hardware/manufacture/desktop/add-and-remove-drivers-to-an-offline-windows-image?view=windows-11).
- [Provision AppX packages into an offline image](https://learn.microsoft.com/powershell/module/dism/add-appxprovisionedpackage).
- [Unattended Windows Setup](https://learn.microsoft.com/windows-hardware/customize/desktop/unattend/).
- [Windows Setup OOBE pass](https://learn.microsoft.com/windows-hardware/manufacture/desktop/oobesystem?view=windows-11).
- [FirstLogonCommands](https://learn.microsoft.com/windows-hardware/customize/desktop/unattend/microsoft-windows-shell-setup-firstlogoncommands).
- [Fido upstream repository and GPL-3.0-or-later license](https://github.com/pbatard/Fido).

These references are starting points, not blanket permission to use every API, setting or command in every Windows edition/build. Re-check support for the exact target Windows release before implementation.
