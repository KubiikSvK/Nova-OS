# Graph Report - NOVA-OS  (2026-12-12)

## Corpus Check
- 46 files · ~5,681 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 10 file(s) not represented in the graph (top: (none) 3, .resw 3, .ico 1)

## Summary
- 289 nodes · 403 edges · 34 communities (17 shown, 17 thin omitted)
- Extraction: 87% EXTRACTED · 13% INFERRED · 0% AMBIGUOUS · INFERRED: 53 edges (avg confidence: 0.86)
- Token cost: 120 input · 240 output

## Graph Freshness
- Built from commit: `b0e4e3eb`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Data Models & Services
- Navigation & MainPage
- App Startup & Window
- ViewModelLocator.ViewModelLocator
- NovaOS.Builder.Services
- DashboardPage
- Project Config & SDKs
- NovaConfiguration
- AGENTS Dev Workflow
- NovaOS.Builder.Models
- LockScreen Logo
- Theme Resources
- Targetsize 24 Icon
- Targetsize 48 Icon
- Store Logo
- Wide310 Logo
- BuildConfigurationViewModel
- NØVA OS Builder — Project Status
- NØVA OS Builder
- Third-Party Notices
- Development Guide
- Roadmap
- Changelog
- KNOWN_ISSUES.md
- README.md

## God Nodes (most connected - your core abstractions)
1. `DashboardViewModel` - 20 edges
2. `NovaConfiguration` - 12 edges
3. `BuildConfigurationViewModel` - 12 edges
4. `MainViewModel` - 11 edges
5. `NovaOS.Builder.Models` - 11 edges
6. `ProjectStatus` - 11 edges
7. `IConfigurationService` - 11 edges
8. `BuildConfigInfo` - 10 edges
9. `App` - 9 edges
10. `ConfigurationService` - 9 edges

## Surprising Connections (you probably didn't know these)
- `Architecture` --references--> `ActivityItem`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Models/ActivityItem.cs
- `Architecture` --references--> `WindowsSourceInfo`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Models/WindowsSourceInfo.cs
- `Architecture` --references--> `INavigationService`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Services/INavigationService.cs
- `Architecture` --references--> `BuildConfigInfo`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Models/BuildConfigInfo.cs
- `Architecture` --references--> `ProjectStatus`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Models/ProjectStatus.cs

## Import Cycles
- None detected.

## Communities (34 total, 17 thin omitted)

### Community 0 - "Data Models & Services"
Cohesion: 0.09
Nodes (22): Architecture, BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled, ProjectStatus (+14 more)

### Community 1 - "Navigation & MainPage"
Cohesion: 0.11
Nodes (10): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, INavigationService, NavigationService (+2 more)

### Community 2 - "App Startup & Window"
Cohesion: 0.12
Nodes (11): Application, App, DispatcherQueue, Window, WindowHandle, AppTitleBar, RootFrame, Window (+3 more)

### Community 3 - "ViewModelLocator.ViewModelLocator"
Cohesion: 0.09
Nodes (10): BuildIsoViewModel, SettingsViewModel, WindowsSourceViewModel, Page, LanguageComboBox, Page, SettingsPage, Page (+2 more)

### Community 4 - "NovaOS.Builder.Services"
Cohesion: 0.11
Nodes (5): NovaOS.Builder.Views, NovaOS.Builder.ViewModels, NovaOS.Builder.Services, NovaOS.Builder, BuildIsoPage

### Community 5 - "DashboardPage"
Cohesion: 0.25
Nodes (4): ViewModelLocator, Page, DashboardPage, ViewModel

### Community 7 - "Project Config & SDKs"
Cohesion: 0.25
Nodes (8): net10.0-windows10.0.26100.0, NovaOS.Builder, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231), Microsoft.Windows.SDK.BuildTools.WinApp (0.8.0), Microsoft.WindowsAppSDK (2.7.2), Microsoft.NET.Sdk

### Community 8 - "NovaConfiguration"
Cohesion: 0.15
Nodes (9): NovaConfiguration, IsApplied, LastModified, SchemaVersion, SelectedProfile, ConfigurationService, Current, IConfigurationService (+1 more)

### Community 10 - "AGENTS Dev Workflow"
Cohesion: 0.33
Nodes (6): Development Workflow, MSIX Package, WinApp CLI, Windows App SDK, WinUI 3 App, WinUI Plugin

### Community 11 - "NovaOS.Builder.Models"
Cohesion: 0.08
Nodes (17): NovaOS.Builder.Models, ActivityItem, Description, Icon, TimeAgo, NovaProfile, Everyday, Gaming (+9 more)

### Community 12 - "LockScreen Logo"
Cohesion: 0.83
Nodes (4): Circle, Diagonal Cross, Lock Screen Logo, Square Frame

### Community 25 - "BuildConfigurationViewModel"
Cohesion: 0.28
Nodes (5): BuildConfigurationViewModel, Configuration, Page, BuildConfigurationPage, ViewModel

### Community 26 - "NØVA OS Builder — Project Status"
Cohesion: 0.29
Nodes (6): Build status, Current Milestone, Implemented, Non-functional by design, NØVA OS Builder — Project Status, Partial / Placeholder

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

## Knowledge Gaps
- **61 isolated node(s):** `Window`, `DispatcherQueue`, `WindowHandle`, `NavigationView`, `Frame` (+56 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 139 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **17 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `DashboardViewModel` connect `Data Models & Services` to `NovaConfiguration`, `ViewModelLocator.ViewModelLocator`, `NovaOS.Builder.Services`, `DashboardPage`?**
  _High betweenness centrality (0.111) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `DashboardViewModel` (e.g. with `Get` and `Page`) actually correct?**
  _`DashboardViewModel` has 2 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Window`, `DispatcherQueue`, `WindowHandle` to the rest of the system?**
  _61 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Data Models & Services` be split into smaller, more focused modules?**
  _Cohesion score 0.08558558558558559 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `Navigation & MainPage` to `App Startup & Window`, `ViewModelLocator.ViewModelLocator`, `NovaOS.Builder.Services`?**
  _High betweenness centrality (0.092) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `NovaConfiguration` (e.g. with `ConfigurationService.Load()` and `ConfigurationService.Reset()`) actually correct?**
  _`NovaConfiguration` has 2 INFERRED edges - model-reasoned connections that need verification._
- **Should `Navigation & MainPage` be split into smaller, more focused modules?**
  _Cohesion score 0.1111111111111111 - nodes in this community are weakly interconnected._