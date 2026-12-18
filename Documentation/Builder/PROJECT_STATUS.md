# NØVA OS Builder — Project Status

## Current Milestone
Milestone 1 — Phase 1 (Localization Foundation) + Visual Identity 2.0 + Design System 2.0 groundwork + Configuration Persistence Integration. Windows image inspection and ISO build pipelines implemented; runtime verification pending.

## Implemented
- WinUI 3 application (.NET 10, Windows App SDK 2.7.2) with MVVM (CommunityToolkit.Mvvm 8.4.2)
- NavigationView with 4 pages: Dashboard, Windows Source, Build Configuration, Build ISO + Settings
- Cosmic purple/graphite theme (ThemeResources.xaml), Exo 2 variable font
- Localization infrastructure: .resw for cs-CZ, en-US, sk-SK; OS language detection on first launch; persisted manual selection; restart hint
- Language selector on Settings page
- Legacy Build Configuration currently exposes 3 selectable profiles (Gaming, Gaming & Streaming, Everyday) and persists selection to JSON; this is existing code only and conflicts with the newly accepted profile-neutral ISO target. It is not the desired Wizard flow and must be retired/refactored in a separately authorized implementation task.
- Configuration model (`NovaConfiguration`) with `NovaProfile` enum (NotSelected/Gaming/GamingAndStreaming/Everyday), SchemaVersion, IsApplied, LastModified
- Configuration service (`IConfigurationService`/`ConfigurationService`) with JSON persistence to `ApplicationData.Current.LocalFolder/nova-config.json`; safe fallback on invalid/missing file; Reset restores defaults
- IConfigurationService registered as singleton in DI (ViewModelLocator); loaded during App.OnLaunched
- BuildConfigurationViewModel consumes IConfigurationService: `SelectProfile()` persists immediately
- DashboardViewModel consumes IConfigurationService: displays persisted profile name or "Not configured"
- Windows Source InfoBar localized (Czech per spec)
- Tagline "Your setup. Your experience."
- Fabricated Dashboard values removed (no optimization counts, no fake activity entries)
- Windows image inspection (IWindowsImageInspector/WindowsImageInspector): SHA-256, ISO mount via Mount-DiskImage, DISM /Get-ImageInfo, edition/index discovery, architecture/build/languages parsing, elevated PowerShell, cleanup
- Build ISO generation (BuildIsoViewModel): source ISO mount, robocopy, DISM /Mount-Image, legacy profile marker, MSIX provisioning, /Unmount-Image /Commit, oscdimg ISO creation, output SHA-256, manifest/history; target design removes profile-specific marker/tweak behavior.
- Project persistence (IProjectService/ProjectService): JSON per project, index.json, CRUD
- WindowsSourceViewModel: browse/inspect, edition list, selection persists to project, ChecksumCalculated set true
- WindowsSourceSelection and WindowsImageIndexInfo shared contract models
- ChecksumCalculated field set true on successful inspect

## Partial / Placeholder
- WindowsDownloadViewModel: LoadReleases works; Download calls provider.ResolveDownloadAsync which throws NotSupportedException (intentionally blocked, NOT_SUPPORTED)
- BuildIso runtime: mounted_check always true, oscdimg hardcoded path, no elevation handling for DISM mount (unverified)
- Granular component selection (placeholder notice)
- Recent Activity (empty state, no real activity data)
- Project status data is static (ProjectStatus, BuildConfigInfo) with honest "Not configured" defaults
- SettingsViewModel (empty placeholder)

## Build status
Last build: Debug success (0 errors, 0 warnings); Release success with PublishTrimmed=false (0 errors, 0 warnings). Trimmed Release blocked by pre-existing MSIX tooling (NETSDK1102).

## Accepted target architecture — profile-neutral ISO
- The Wizard target flow is Windows Source → Build ISO → Completion. There is no profile-selection step or Gaming/Streaming/Everyday choice before ISO compilation.
- Builder applies one universal, hardware-independent offline baseline to every generated ISO.
- Welcome owns first-run hardware detection and initial post-install configuration.
- Control Center owns ongoing runtime usage profiles (Gaming, Streaming, Everyday), hardware-aware tuning, user overrides and rollback.
- Existing profile-selection UI, persisted profile model and build profile marker are legacy code pending a separately authorized implementation change. This status update does not claim they have been removed.
