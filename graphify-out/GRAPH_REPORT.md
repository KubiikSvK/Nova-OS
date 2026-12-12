# Graph Report - NOVA-OS  (2026-12-12)

## Corpus Check
- 50 files · ~8,699 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 10 file(s) not represented in the graph (top: (none) 3, .resw 3, .ico 1)

## Summary
- 387 nodes · 524 edges · 34 communities (18 shown, 16 thin omitted)
- Extraction: 87% EXTRACTED · 13% INFERRED · 0% AMBIGUOUS · INFERRED: 67 edges (avg confidence: 0.87)
- Token cost: 120 input · 240 output

## Graph Freshness
- Built from commit: `05b083f5`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- DashboardViewModel
- MainViewModel
- App
- ViewModelLocator.ViewModelLocator
- microsoft_ui_xaml
- ConfigurationSetting
- NovaOS.Builder
- Architecture
- WinApp CLI
- NovaOS.Builder.Models
- Diagonal Cross
- ThemeResources.xaml
- logo
- Square44x44Logo.targetsize-48_altform-lightunplated
- logo
- NovaOS logo (Wide310x150Logo.scale-200)
- BuildConfigurationViewModel
- NØVA OS
- NØVA OS Builder
- Third-Party Notices
- Development Guide
- Roadmap
- Changelog
- KNOWN_ISSUES.md
- NØVA OS

## God Nodes (most connected - your core abstractions)
1. `DashboardViewModel` - 21 edges
2. `BuildConfigurationViewModel` - 19 edges
3. `NovaConfiguration` - 16 edges
4. `Architecture` - 16 edges
5. `NØVA OS` - 15 edges
6. `NØVA OS` - 14 edges
7. `ConfigurationSetting` - 13 edges
8. `NovaProfile` - 12 edges
9. `MainViewModel` - 12 edges
10. `NovaOS.Builder.Models` - 11 edges

## Surprising Connections (you probably didn't know these)
- `Architecture` --references--> `DashboardViewModel`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/ViewModels/DashboardViewModel.cs
- `Architecture` --references--> `BuildConfigInfo`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Models/BuildConfigInfo.cs
- `Architecture` --references--> `WindowsSourceInfo`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Models/WindowsSourceInfo.cs
- `Architecture` --references--> `INavigationService`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Services/INavigationService.cs
- `Architecture` --references--> `IProjectDataService`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Services/IProjectDataService.cs

## Import Cycles
- None detected.

## Communities (34 total, 16 thin omitted)

### Community 0 - "DashboardViewModel"
Cohesion: 0.09
Nodes (14): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled, IProjectDataService, ProjectDataService (+6 more)

### Community 1 - "MainViewModel"
Cohesion: 0.12
Nodes (10): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, INavigationService, NavigationService (+2 more)

### Community 2 - "App"
Cohesion: 0.12
Nodes (11): Application, App, DispatcherQueue, Window, WindowHandle, AppTitleBar, RootFrame, Window (+3 more)

### Community 3 - "ViewModelLocator.ViewModelLocator"
Cohesion: 0.06
Nodes (16): NovaOS.Builder.Views, ViewModelLocator, BuildIsoViewModel, SettingsViewModel, WindowsSourceViewModel, Page, BuildIsoPage, Page (+8 more)

### Community 4 - "microsoft_ui_xaml"
Cohesion: 0.11
Nodes (5): NovaOS.Builder, NovaOS.Builder.Converters, BoolToVisibilityConverter, SelectedCardBackgroundConverter, SelectedCardBorderBrushConverter

### Community 5 - "ConfigurationSetting"
Cohesion: 0.07
Nodes (25): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+17 more)

### Community 7 - "NovaOS.Builder"
Cohesion: 0.25
Nodes (8): net10.0-windows10.0.26100.0, NovaOS.Builder, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231), Microsoft.Windows.SDK.BuildTools.WinApp (0.8.0), Microsoft.WindowsAppSDK (2.7.2), Microsoft.NET.Sdk

### Community 8 - "Architecture"
Cohesion: 0.05
Nodes (33): Architecture, Build status, Current Milestone, Implemented, Non-functional by design, NØVA OS Builder — Project Status, Partial / Placeholder, ActivityItem (+25 more)

### Community 10 - "WinApp CLI"
Cohesion: 0.33
Nodes (6): Development Workflow, MSIX Package, WinApp CLI, Windows App SDK, WinUI 3 App, WinUI Plugin

### Community 11 - "NovaOS.Builder.Models"
Cohesion: 0.14
Nodes (9): NovaOS.Builder.ViewModels, NovaOS.Builder.Services, NovaOS.Builder.Models, WindowsSourceInfo, Architecture, ChecksumStatus, Edition, IsLoaded (+1 more)

### Community 12 - "Diagonal Cross"
Cohesion: 0.83
Nodes (4): Circle, Diagonal Cross, Lock Screen Logo, Square Frame

### Community 25 - "BuildConfigurationViewModel"
Cohesion: 0.13
Nodes (11): BuildConfigurationViewModel, Get, IsEverydaySelected, IsGamingSelected, IsGamingStreamingSelected, ResetConfigurationCommand, SelectedProfile, SelectProfileCommand (+3 more)

### Community 26 - "NØVA OS"
Cohesion: 0.09
Nodes (22): Aktuální stav vývoje, Běžné používání, Ekosystém NØVA, Gaming, Gaming & Streaming, Licence, NØVA Builder, NØVA Control Center (+14 more)

### Community 27 - "NØVA OS Builder"
Cohesion: 0.29
Nodes (6): Docs, Licensing, NØVA OS Builder, Prerequisites, Status, Tech stack

### Community 28 - "Third-Party Notices"
Cohesion: 0.29
Nodes (6): CommunityToolkit.Mvvm 8.4.2 — MIT, Exo 2 font — SIL Open Font License 1.1 (see Assets/Fonts/OFL.txt), Microsoft.Extensions.DependencyInjection 11.0.1 — MIT, Microsoft.Windows.SDK.BuildTools — Microsoft, Microsoft.WindowsAppSDK 2.7.2 — Microsoft Software License, Third-Party Notices

### Community 29 - "Development Guide"
Cohesion: 0.40
Nodes (4): Build, Development Guide, Prerequisites, Structure

### Community 30 - "Roadmap"
Cohesion: 0.40
Nodes (4): Completed, Current, Future, Roadmap

### Community 33 - "NØVA OS"
Cohesion: 0.09
Nodes (21): Current development status, Design identity, Everyday, Gaming, Gaming & Streaming, Genuine Windows media and licensing, License, NØVA Builder (+13 more)

## Knowledge Gaps
- **89 isolated node(s):** `NotSelected`, `Gaming`, `GamingAndStreaming`, `Everyday`, `Default` (+84 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 206 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **16 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Architecture` connect `Architecture` to `DashboardViewModel`, `MainViewModel`, `App`, `ViewModelLocator.ViewModelLocator`, `NovaOS.Builder.Models`?**
  _High betweenness centrality (0.158) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `DashboardViewModel` (e.g. with `Architecture` and `Page`) actually correct?**
  _`DashboardViewModel` has 2 INFERRED edges - model-reasoned connections that need verification._
- **What connects `NotSelected`, `Gaming`, `GamingAndStreaming` to the rest of the system?**
  _89 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `DashboardViewModel` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `App`, `ViewModelLocator.ViewModelLocator`, `Architecture`, `NovaOS.Builder.Models`, `BuildConfigurationViewModel`?**
  _High betweenness centrality (0.073) - this node is a cross-community bridge._
- **Are the 4 inferred relationships involving `BuildConfigurationViewModel` (e.g. with `Get` and `ResetConfigurationCommand`) actually correct?**
  _`BuildConfigurationViewModel` has 4 INFERRED edges - model-reasoned connections that need verification._
- **Should `MainViewModel` be split into smaller, more focused modules?**
  _Cohesion score 0.12318840579710146 - nodes in this community are weakly interconnected._