# NØVA OS Builder — Project Status

## Current Milestone
Milestone 1 — Phase 1 (Localization Foundation) + Visual Identity 2.0 + Design System 2.0 groundwork. Configuration serialization, DISM/ISO pipelines intentionally inactive per safety rules.

## Implemented
- WinUI 3 application (.NET 10, Windows App SDK 2.7.2) with MVVM (CommunityToolkit.Mvvm 8.4.2)
- NavigationView with 4 pages: Dashboard, Windows Source, Build Configuration, Build ISO + Settings
- Cosmic purple/graphite theme (ThemeResources.xaml), Exo 2 variable font
- Localization infrastructure: .resw for cs-CZ, en-US, sk-SK; OS language detection on first launch; persisted manual selection; restart hint
- Language selector on Settings page
- Build Configuration: 3 profiles (Gaming, Gaming & Streaming, Everyday) with Czech/English/Slovak strings
- Windows Source InfoBar localized (Czech per spec)
- Tagline "Your setup. Your experience."

## Partial / Placeholder
- Build ISO generation (disabled per safety rules)
- Source image inspection (placeholder)
- Granular component selection (placeholder notice)
- Recent Activity (static ListView, no real activity data)
- Project status data is static/mock (ProjectStatus, BuildConfigInfo)

## Non-functional by design
- DISM, ISO creation, Windows image servicing — excluded by project safety constraints.

## Build status
Last build: success, 0 errors, 0 warnings.