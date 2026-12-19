# NØVA OS

### Your setup. Your experience.

**A personalized Windows experience, built around performance,
simplicity and control.**

NØVA OS is a Windows customization and deployment project. Its goal is
to make it easier to create a clean, thoughtfully configured Windows
environment using genuine Microsoft installation media.

The project is being developed as an ecosystem of tools centered around
a desktop application. It aims to bring installation media management,
system profiles, configuration and deployment workflows together in one
consistent experience.

> **Project status:** Early development. Several capabilities described
> below are planned and are not yet available.

## Project vision

Windows should adapt to the user --- not the other way around.

NØVA OS focuses on:

-   **Performance** --- reduce unnecessary background activity and
    unwanted components where appropriate.
-   **Simplicity** --- make system configuration accessible through a
    modern graphical interface.
-   **Privacy** --- provide transparent, privacy-conscious configuration
    options.
-   **Stability** --- preserve essential Windows functionality, security
    and compatibility.
-   **Personalization** --- let users choose how their system should be
    configured.
-   **Transparency** --- make changes understandable and, where
    practical, reversible.

NØVA OS is not a replacement operating system or a modified Windows
distribution. It is intended to work with genuine Windows installation
media and configure the installation experience around the user's
choices.

## The NØVA ecosystem

### NØVA Builder

The central desktop application and the foundation of the project.

Planned capabilities:

-   Importing an existing Windows ISO.
-   Downloading genuine Windows installation media through official
    Microsoft distribution channels, where supported.
-   Inspecting installation images, editions and architectures.
-   Configuring a system profile.
-   Preparing customized installation media.
-   Validating build inputs and outputs.

### NØVA Installer

A guided installation experience for deploying a configured Windows
environment.

Planned capabilities:

-   A consistent NØVA-branded installation workflow.
-   Automated configuration provisioning.
-   Clear installation status and error handling.
-   Recovery-friendly installation steps.

### NØVA Welcome

A first-run experience after Windows installation.

Planned capabilities:

-   Optional application installation.
-   Hardware-aware driver recommendations.
-   Initial system configuration.
-   User preferences and personalization.

### NØVA Control Center

A management application for the installed system.

Planned capabilities:

-   Application management and update monitoring.
-   Gaming and system configuration options.
-   Privacy settings.
-   Theme management.
-   System diagnostics.
-   Restore defaults and configuration recovery.

*These components describe the intended direction of the project. They
are not all implemented or available today.*

## System profiles

NØVA OS is designed around three profiles:

### Gaming

For systems primarily used for gaming.

-   Reduce unnecessary background activity.
-   Remove unwanted preinstalled applications where safe.
-   Apply gaming-oriented configuration.
-   Preserve essential Windows, gaming and driver functionality.

### Gaming & Streaming

For users who play games and create or broadcast content.

-   Gaming-oriented configuration.
-   Preserve compatibility with OBS and streaming applications.
-   Retain required audio, capture and recording functionality.
-   Balance background resource usage with streaming needs.

### Everyday

For general everyday computer use.

-   A clean Windows experience.
-   Fewer unnecessary preinstalled applications.
-   Privacy-conscious configuration.
-   Broad application and hardware compatibility.

Profiles are intended to remain transparent and configurable. A profile
selection must not be presented as an optimization already applied
unless the corresponding operations have actually completed.

## Design identity

NØVA OS follows a premium, futuristic software design direction:

-   Graphite and cosmic-purple foundations.
-   Restrained violet accents and metallic-silver details.
-   Layered surfaces, subtle lighting and controlled gradients.
-   Clear information hierarchy and consistent interactions.
-   Exo 2 typography.

The goal is a distinctive and polished product experience --- not an
overloaded gaming interface.

## Technology

  Technology                                 Purpose
  ------------------------------------------ -----------------------------------------
  C#                                         Application development
  .NET 10                                    Application framework
  WinUI 3                                    Desktop user interface
  Windows App SDK                            Windows application platform
  CommunityToolkit.Mvvm                      MVVM implementation
  Microsoft.Extensions.DependencyInjection   Dependency injection
  System.Text.Json                           Configuration persistence
  Windows ADK                                Planned deployment and media operations
  PowerShell                                 Planned provisioning and automation
  Git                                        Version control

The application is structured to separate its UI, models, services and
view models.

## SDK and package version pinning

NØVA OS pins its .NET SDK and centralizes NuGet package versions so that
everyone building the project uses the same toolchain and dependency set.

## Skill Inventory

See [Documentation/SkillInventory.md](Documentation/SkillInventory.md) for the complete inventory of installed and discoverable skills.

-   **global.json** pins the .NET SDK to `10.0.0` with `rollForward` set to
    `latestPatch`, so the latest 10.0.x patch is used while the major/minor
    version stays fixed.
-   **Directory.Packages.props** centralizes the versions of all NuGet packages
    consumed by the ecosystem (WinUI 3, Windows App SDK, CommunityToolkit.Mvvm,
    Microsoft.Extensions.*, Microsoft.Data.Sqlite, MSTest, Moq, and others).
    Individual projects reference these packages without a hardcoded version so
    a single file is the source of truth.

No preview SDKs or mixed .NET versions are used. The target framework is
`net10.0-windows10.0.26100.0` for UI projects and `net10.0` for non-UI
libraries.

## Current development status

**Stage: Early development / Alpha foundation**

The current priority is to establish a reliable Builder foundation
before implementing the complete installation-media pipeline.

  Area                                   Status
  -------------------------------------- ------------------------
  WinUI 3 application foundation         In development
  Navigation and application structure   Implemented
  Initial visual identity                Implemented
  Localization foundation                Implemented
  Configuration model                    Implemented
  JSON configuration persistence         Initial implementation
  Three system profiles                  Initial UI integration
  Dashboard                              In development
  Windows media inspection               Planned
  Automatic Windows ISO download         Planned
  ISO preparation engine                 Planned
  Automated provisioning                 Planned
  NØVA Installer                         Planned
  NØVA Welcome                           In development (foundation)
  NØVA Control Center                    In development (foundation)

Status labels describe the development state and do not imply that
planned features are already functional.

## Genuine Windows media and licensing

NØVA OS is intended to use genuine, unmodified Windows installation
media obtained from Microsoft or another explicitly authorized
distribution channel.

Project principles:

-   Do not use modified third-party Windows images.
-   Do not distribute Microsoft's proprietary Windows installation
    images.
-   Do not provide product keys or bypass Windows activation.
-   Users are responsible for having an appropriate Windows license.
-   Preserve essential Windows security features and system
    functionality.
-   Verify downloaded or imported media before using it.

NØVA OS configures the installation experience; it does not grant a
Windows license.

## Repository structure

The repository may evolve as the project grows. Its current organization
separates the Builder application, documentation, configuration and
generated architecture information.

``` text
NOVA-OS/
├── NovaOS.Builder/            (WinUI app + Documentation/Vision/)
├── NovaOS.ControlCenter/      (WinUI app + Documentation/Vision/)
├── NovaOS.Welcome/            (WinUI app + Documentation/Vision/)
├── NovaOS.Shared.Contracts/   (shared .NET contracts)
├── Documentation/             (centralized docs index)
│   ├── Builder/
│   ├── ControlCenter/
│   ├── Welcome/
│   ├── SharedContracts/
│   └── History/
├── graphify-out/              (generated artifacts)
├── NovaOS.slnx
├── README.md
├── README.cs-CZ.md
└── .gitignore
```

See the central documentation index at [Documentation/README.md](Documentation/README.md).

## Roadmap

  Milestone    Focus
  ------------ --------------------------------------------------
  0.1 Alpha    Application foundation and visual identity
  0.2          Windows media inspection and ISO engine
  0.3          Configuration profiles, privacy and optimization
  0.4          NØVA branding and installation experience
  0.5          First-run Welcome and application catalog
  0.6          Control Center and update management
  0.9 Beta     Integration, testing and stabilization
  1.0 Stable   Initial stable ecosystem release

Milestones are development goals, not promised release dates. Scope and
sequencing may change as the project is validated.

## Project principles

1.  Use genuine Windows installation sources.
2.  Never bypass Windows licensing or activation.
3.  Preserve essential security and system functionality.
4.  Do not make fabricated performance or optimization claims.
5.  Do not hide or misrepresent system changes.
6.  Keep optional application installation under user control.
7.  Make configuration behavior understandable and recoverable.

## License

NØVA OS is a proprietary project. All rights are reserved by the
copyright holder.

No permission is granted to copy, modify, redistribute or commercially
exploit this project without prior written authorization, except where
applicable law or the terms of a third-party component provide
otherwise.

Third-party dependencies, fonts and other external assets remain subject
to their respective licenses. See the project `LICENSE` and
`THIRD_PARTY_NOTICES.md` files for details.

------------------------------------------------------------------------

## NØVA OS

**Your setup. Your experience.**

*A better Windows experience starts with a better foundation.*
