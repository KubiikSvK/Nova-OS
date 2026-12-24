# NØVA OS Control Center — Project Status

## Current Milestone
Milestone 1 — Phase 1 (Localization Foundation) + Visual Identity 2.0 + Design System 2.0 groundwork + Configuration Persistence Integration. DISM/ISO pipelines intentionally inactive per safety rules.

## Implemented
- WinUI 3 application (.NET 10, Windows App SDK 2.7.2) with MVVM (CommunityToolkit.Mvvm 8.4.2)
- NavigationView with 4 pages: Dashboard, Windows Source, Build Configuration, Build ISO + Settings
- Cosmic purple/graphite theme (ThemeResources.xaml), Exo 2 variable font
- Localization infrastructure: .resw for cs-CZ, en-US, sk-SK; OS language detection on first launch; persisted manual selection; restart hint
- Language selector on Settings page
- Build Configuration: 3 profiles (Gaming, Gaming & Streaming, Everyday) selectable via tapped cards; selection persisted to JSON
- Configuration model (`NovaConfiguration`) with `NovaProfile` enum (NotSelected/Gaming/GamingAndStreaming/Everyday), SchemaVersion, IsApplied, LastModified
- Configuration service (`IConfigurationService`/`ConfigurationService`) with JSON persistence to `ApplicationData.Current.LocalFolder/nova-config.json`; safe fallback on invalid/missing file; Reset restores defaults
- IConfigurationService registered as singleton in DI (ViewModelLocator); loaded during App.OnLaunched
- IProjectService and ISystemInfoService also registered as singletons (ProjectService with CRUD project persistence; SystemInfoService with registry-based host info collection)
- BuildConfigurationViewModel consumes IConfigurationService: `SelectProfile()` persists immediately
- DashboardViewModel consumes IConfigurationService: displays persisted profile name or "Not configured"
- Windows Source InfoBar localized (Czech per spec)
- Tagline "Your setup. Your experience."
- Fabricated Dashboard values removed (no optimization counts, no fake activity entries)

## Partial / Placeholder
- Build ISO generation (disabled per safety rules)
- Source image inspection (placeholder)
- Granular component selection (placeholder notice)
- Recent Activity (empty state; IProjectDataService returns static empty defaults)
- Project status data is static (ProjectStatus, BuildConfigInfo) with honest "Not configured" defaults

## Non-functional by design
- DISM, ISO creation, Windows image servicing — excluded by project safety constraints.

## Build status
Last build: Debug success (0 errors, 0 warnings); Release success with PublishTrimmed=false (0 errors, 0 warnings). Trimmed Release blocked by pre-existing MSIX tooling (NETSDK1102).