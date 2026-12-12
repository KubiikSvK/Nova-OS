# Graph Report - NOVA-OS  (2026-12-12)

## Corpus Check
- 169 files · ~69,097 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 30 file(s) not represented in the graph (top: .resw 9, (none) 6, .ico 3)

## Summary
- 1852 nodes · 3219 edges · 139 communities (107 shown, 32 thin omitted)
- Extraction: 89% EXTRACTED · 11% INFERRED · 0% AMBIGUOUS · INFERRED: 339 edges (avg confidence: 0.81)
- Token cost: 120 input · 240 output

## Graph Freshness
- Built from commit: `b114d203`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- TextBlock
- App
- HostSystemInfo
- DashboardViewModel
- DashboardViewModel
- DashboardViewModel
- Type
- NOVA_CONTROL_CENTER.md
- HostSystemInfo
- HostSystemInfo
- NavigationService
- IProjectService
- WindowsSourceInspectionResult
- Task
- BuildProject
- BuildWizardPage
- NovaConfiguration
- NOVA_WELCOME.md
- BuildProject
- BuildWizardPage
- microsoft_ui_xaml_controls
- NovaOS.Builder.Models
- A. Current Architecture
- NavigationParameters
- NovaOS.Builder
- microsoft_ui_xaml
- NovaOS.Builder
- NØVA OS
- NØVA OS Builder — Redesign 1.0 Phase A: Architecture Audit Report
- BuildIsoViewModel
- ConfigurationSetting
- NovaConfiguration
- NovaConfiguration
- BuildManifest
- WindowsDownloadOption
- BuildConfigInfo
- BuildConfigurationViewModel
- ConfigurationSetting
- ViewModelLocator.ViewModelLocator
- system_text_json_serialization
- NavigationParameters
- App
- NovaProfile
- RoutedEventArgs
- DateTime
- NavigationService
- Task
- NovaOS.Builder.ViewModels
- ConfigurationSetting
- IProjectService
- WindowsDownloadViewModel
- NovaProfile
- ILocalizationService.GetString
- WindowsSourceInfo
- ObservableCollection
- 2. User journey and four-stage Wizard
- MainViewModel
- NovaOS.Builder/Models/BuildProject.cs
- BuildConfigurationViewModel
- INavigationService
- WindowsImageIndexInfo
- MainViewModel
- NovaOS.Welcome/Models/BuildProject.cs
- BuildConfigurationViewModel
- NovaOS.ControlCenter
- SystemInfoService
- NovaOS.Welcome
- WindowsSourceSelection
- ProjectStatus
- IProjectService
- BuildConfigurationPage
- BuildConfigInfo
- WindowsSourceSelection
- INavigationService
- BuildConfigInfo
- WindowsSourceSelection
- ProjectStatus
- NovaConfiguration
- Stage 3 — Build & Deployment
- DriveInfoModel
- SystemInfoService
- BuildConfigurationPage
- SettingState
- SystemInfoService
- BuildIsoViewModel
- NavigationGuardResult
- BuildConfigurationPage
- BuildIsoViewModel
- WindowsSourceViewModel
- WindowsSourceViewModel
- BuildConfigurationPage
- ProjectStatus
- DriveInfoModel
- BackButton
- Third-Party Notices
- WindowsDownloadPage
- SettingState
- ViewModelLocator.ViewModelLocator
- WinApp CLI
- BuildIsoPage
- NavigationGuardResult
- DashboardPage
- BuildIsoPage
- DashboardPage
- Frame
- MainPage.NavView_SelectionChanged
- ViewModelLocator.ViewModelLocator
- Roadmap
- WindowsSourcePage
- ChecklistItem
- LocalizationService
- BuildIsoPage
- Square150x150Logo.scale-200.png
- Changelog
- NovaOS.Builder/App.xaml
- KNOWN_ISSUES.md
- NovaOS.Builder/Styles/ThemeResources.xaml
- NovaOS.ControlCenter/Styles/ThemeResources.xaml
- assets
- logo
- Square44x44Logo.targetsize-48_altform-lightunplated
- diagonal X cross
- WindowsSourcePage

## God Nodes (most connected - your core abstractions)
1. `DashboardViewModel` - 59 edges
2. `DashboardViewModel` - 58 edges
3. `DashboardViewModel` - 58 edges
4. `TextBlock` - 36 edges
5. `HostSystemInfo` - 33 edges
6. `HostSystemInfo` - 33 edges
7. `HostSystemInfo` - 33 edges
8. `BuildProject` - 33 edges
9. `BuildProject` - 32 edges
10. `BuildProject` - 32 edges

## Surprising Connections (you probably didn't know these)
- `Core services/interfaces` --references--> `IProjectService`  [INFERRED]
  NovaOS.Builder/Documentation/Vision/NOVA_OS_BUILDER.md → NovaOS.Builder/Services/IProjectService.cs
- `Implemented` --references--> `IConfigurationService`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_STATUS.md → NovaOS.Builder/Services/IConfigurationService.cs
- `Key Abstractions` --references--> `IConfigurationService`  [INFERRED]
  NovaOS.Builder/Documentation/REDESIGN_1.0_PHASE_A_AUDIT.md → NovaOS.Builder/Services/IConfigurationService.cs
- `Services` --references--> `IConfigurationService`  [INFERRED]
  NovaOS.Builder/Documentation/REDESIGN_1.0_PHASE_A_AUDIT.md → NovaOS.Builder/Services/IConfigurationService.cs
- `Architecture` --references--> `ActivityItem`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Models/ActivityItem.cs

## Import Cycles
- None detected.

## Communities (139 total, 32 thin omitted)

### Community 0 - "TextBlock"
Cohesion: 0.05
Nodes (53): Page, Step01Label, Step02Label, Step03Label, Step04Label, StepProgress, StepTitleText, WizardFrame (+45 more)

### Community 1 - "App"
Cohesion: 0.12
Nodes (11): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, Tagline, BackButton, CancelButton (+3 more)

### Community 2 - "HostSystemInfo"
Cohesion: 0.06
Nodes (37): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent, HostSystemInfo, ActivationStatus (+29 more)

### Community 3 - "DashboardViewModel"
Cohesion: 0.07
Nodes (28): HostSystemInfo, ActivationStatus, Architecture, AvailableRamBytes, BiosManufacturer, BiosVersion, CpuModel, CpuUsagePercent (+20 more)

### Community 4 - "DashboardViewModel"
Cohesion: 0.06
Nodes (34): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+26 more)

### Community 5 - "DashboardViewModel"
Cohesion: 0.06
Nodes (33): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+25 more)

### Community 6 - "Type"
Cohesion: 0.07
Nodes (25): BuildProjectJsonContext, NovaConfigurationJsonContext, BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured (+17 more)

### Community 7 - "NOVA_CONTROL_CENTER.md"
Cohesion: 0.07
Nodes (29): TweakApplicationTarget, OfflineImage, PostInstall, TweakCategory, Branding, Compatibility, Debloat, Gaming (+21 more)

### Community 8 - "HostSystemInfo"
Cohesion: 0.10
Nodes (19): BuildProject, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt, Name (+11 more)

### Community 9 - "HostSystemInfo"
Cohesion: 0.06
Nodes (33): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+25 more)

### Community 10 - "NavigationService"
Cohesion: 0.22
Nodes (3): NovaOS.ControlCenter.Converters, NovaOS.Welcome.Converters, NovaOS.Builder.Converters

### Community 11 - "IProjectService"
Cohesion: 0.10
Nodes (10): BoolToVisibilityConverter, InverseBoolConverter, SelectedCardBackgroundConverter, SelectedCardBorderBrushConverter, BoolToVisibilityConverter, SelectedCardBackgroundConverter, SelectedCardBorderBrushConverter, BoolToVisibilityConverter (+2 more)

### Community 12 - "WindowsSourceInspectionResult"
Cohesion: 0.12
Nodes (14): BuildProject, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt, Name (+6 more)

### Community 13 - "Task"
Cohesion: 0.11
Nodes (17): WindowsSourceViewModel, Architecture, BrowseCommand, Build, ChecksumStatus, Editions, Get, InspectCommand (+9 more)

### Community 14 - "BuildProject"
Cohesion: 0.07
Nodes (28): 10. Data, persistence and history, 11. Localization and design, 12. Security and privacy, 13. Testing, 14. Graphify and development workflow, 15. Open decisions, 1. Mission, 2. Product goals (+20 more)

### Community 15 - "BuildWizardPage"
Cohesion: 0.17
Nodes (7): NavigationService, NavigationGuard, NavigationParameters, NavigationRoute, BuildWizard, Dashboard, Settings

### Community 16 - "NovaConfiguration"
Cohesion: 0.06
Nodes (36): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent, HostSystemInfo, ActivationStatus (+28 more)

### Community 17 - "NOVA_WELCOME.md"
Cohesion: 0.11
Nodes (13): BuildIsoViewModel, Error, IsBuilding, OutputDirectory, OutputFileName, OutputPath, OutputSha256, Progress (+5 more)

### Community 18 - "BuildProject"
Cohesion: 0.07
Nodes (29): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success (+21 more)

### Community 19 - "BuildWizardPage"
Cohesion: 0.08
Nodes (25): 10. Handoff to Control Center, 11. Technical architecture, 12. Frameworks, libraries and tools, 13. UI, accessibility and localization, 14. Security and reliability, 15. Testing strategy, 16. Graphify and development workflow, 17. Open decisions and prototypes (+17 more)

### Community 20 - "microsoft_ui_xaml_controls"
Cohesion: 0.22
Nodes (3): NovaOS.Builder.Views, NovaOS.Builder.ViewModels, NovaOS.Builder

### Community 21 - "NovaOS.Builder.Models"
Cohesion: 0.18
Nodes (9): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, IProjectService, Current, Projects (+1 more)

### Community 22 - "A. Current Architecture"
Cohesion: 0.09
Nodes (22): Aktuální stav vývoje, Běžné používání, Ekosystém NØVA, Gaming, Gaming & Streaming, Licence, NØVA Builder, NØVA Control Center (+14 more)

### Community 23 - "NavigationParameters"
Cohesion: 0.18
Nodes (7): NavigationService, NavigationGuard, NavigationParameters, NavigationRoute, BuildWizard, Dashboard, Settings

### Community 24 - "NovaOS.Builder"
Cohesion: 0.20
Nodes (9): net10.0, net10.0-windows10.0.26100.0, NovaOS.Builder, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231), Microsoft.Windows.SDK.BuildTools.WinApp (0.8.0), Microsoft.WindowsAppSDK (2.7.2) (+1 more)

### Community 25 - "microsoft_ui_xaml"
Cohesion: 0.09
Nodes (21): Current development status, Design identity, Everyday, Gaming, Gaming & Streaming, Genuine Windows media and licensing, License, NØVA Builder (+13 more)

### Community 26 - "NovaOS.Builder"
Cohesion: 0.15
Nodes (13): WindowsSourceInspectionResult, Architecture, Build, Error, ImageFilePath, Indexes, Languages, RequiredWorkspaceBytes (+5 more)

### Community 27 - "NØVA OS"
Cohesion: 0.14
Nodes (13): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, IProjectService, Current, Projects (+5 more)

### Community 28 - "NØVA OS Builder — Redesign 1.0 Phase A: Architecture Audit Report"
Cohesion: 0.17
Nodes (5): NovaOS.Welcome.ViewModels, NovaOS.Welcome.Services, NovaOS.Welcome.Views, NovaOS.Welcome, NovaOS.Welcome.Models

### Community 29 - "BuildIsoViewModel"
Cohesion: 0.27
Nodes (3): NavigationExtensions, NavigationExtensions, NavigationExtensions

### Community 30 - "ConfigurationSetting"
Cohesion: 0.19
Nodes (4): INavigationService, Page, DashboardPage, ViewModel

### Community 31 - "NovaConfiguration"
Cohesion: 0.24
Nodes (4): ConfigurationService, Current, IConfigurationService, Current

### Community 33 - "BuildManifest"
Cohesion: 0.25
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 34 - "WindowsDownloadOption"
Cohesion: 0.13
Nodes (13): WindowsDownloadOption, Architecture, DisplayName, Edition, Id, Language, Product, Source (+5 more)

### Community 35 - "BuildConfigInfo"
Cohesion: 0.17
Nodes (8): NavigationView, ContentFrame, NavView, Page, MainPage, ViewModel, Frame, MainViewModel

### Community 36 - "BuildConfigurationViewModel"
Cohesion: 0.10
Nodes (19): Build status, Current Milestone, Implemented, Non-functional by design, NØVA OS Builder — Project Status, Partial / Placeholder, NovaProfile, Everyday (+11 more)

### Community 38 - "ConfigurationSetting"
Cohesion: 0.06
Nodes (35): Models, ActivityItem, Description, Icon, TimeAgo, ConfigurationSetting, Category, CurrentValue (+27 more)

### Community 39 - "ViewModelLocator.ViewModelLocator"
Cohesion: 0.13
Nodes (14): 10. Phased roadmap, 11. Official references, 1.1 Responsibility boundary, 1. Mission and product definition, 3. Application architecture, 5. Technology and library recommendations, 6. Localization, UI and design, 7. Dashboard requirements (+6 more)

### Community 40 - "system_text_json_serialization"
Cohesion: 0.18
Nodes (4): INavigationService, Page, DashboardPage, ViewModel

### Community 41 - "NavigationParameters"
Cohesion: 0.23
Nodes (6): Page, BuildConfigurationPage, ViewModel, Page, BuildConfigurationPage, ViewModel

### Community 42 - "App"
Cohesion: 0.05
Nodes (29): App, DispatcherQueue, Window, WindowHandle, AppTitleBar, RootFrame, Window, Frame (+21 more)

### Community 43 - "NovaProfile"
Cohesion: 0.18
Nodes (8): Entry & Lifecycle, ContentFrame, NavView, Page, MainPage, ViewModel, Frame, MainViewModel

### Community 44 - "RoutedEventArgs"
Cohesion: 0.18
Nodes (8): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled, IProjectDataService, ProjectDataService

### Community 45 - "DateTime"
Cohesion: 0.14
Nodes (12): DownloadProgress, BytesReceived, Eta, Percent, SpeedBytesPerSec, TotalBytes, WindowsDownloadInfo, DownloadUrl (+4 more)

### Community 46 - "NavigationService"
Cohesion: 0.13
Nodes (8): NavigationService, NavigationGuard, NavigationParameters, NavigationRoute, BuildWizard, Dashboard, Settings, WizardCompletionPage

### Community 47 - "Task"
Cohesion: 0.22
Nodes (3): ProjectService, Current, Projects

### Community 48 - "NovaOS.Builder.ViewModels"
Cohesion: 0.21
Nodes (8): WindowsSourceInfo, Architecture, ChecksumStatus, Edition, IsLoaded, SourcePath, IProjectDataService, ProjectDataService

### Community 49 - "ConfigurationSetting"
Cohesion: 0.19
Nodes (5): NovaOS.ControlCenter.Models, NovaOS.ControlCenter.Views, NovaOS.ControlCenter, NovaOS.ControlCenter.Services, NovaOS.ControlCenter.ViewModels

### Community 50 - "IProjectService"
Cohesion: 0.19
Nodes (7): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, MainViewModel

### Community 51 - "WindowsDownloadViewModel"
Cohesion: 0.12
Nodes (13): WindowsDownloadViewModel, CancelCommand, DestinationPath, DownloadCommand, EtaText, Get, IsDownloading, LoadReleasesCommand (+5 more)

### Community 52 - "NovaProfile"
Cohesion: 0.15
Nodes (12): Architecture, NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides (+4 more)

### Community 53 - "ILocalizationService.GetString"
Cohesion: 0.28
Nodes (3): ILocalizationService, LocalizationService, Tagline

### Community 54 - "WindowsSourceInfo"
Cohesion: 0.17
Nodes (12): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+4 more)

### Community 55 - "ObservableCollection"
Cohesion: 0.18
Nodes (10): NovaProfile, Everyday, Gaming, GamingAndStreaming, NotSelected, ProfileDefinition, Name, Profile (+2 more)

### Community 56 - "2. User journey and four-stage Wizard"
Cohesion: 0.17
Nodes (12): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+4 more)

### Community 57 - "MainViewModel"
Cohesion: 0.20
Nodes (8): BuildConfigurationViewModel, Get, IsEverydaySelected, IsGamingSelected, IsGamingStreamingSelected, ResetConfigurationCommand, SelectedProfile, SelectProfileCommand

### Community 58 - "NovaOS.Builder/Models/BuildProject.cs"
Cohesion: 0.25
Nodes (4): ActivityItem, Description, Icon, TimeAgo

### Community 59 - "BuildConfigurationViewModel"
Cohesion: 0.12
Nodes (15): Audit Verdict, B. Existing Functionality, Build Wizard (guided flow), E. Navigation Proposal, F. Data Architecture, G. Implementation Roadmap (Redesign 1.0 phases), H. Risks & Dependencies, I. Preservation Plan (must keep during redesign) (+7 more)

### Community 60 - "INavigationService"
Cohesion: 0.18
Nodes (11): 1A. Use local ISO, 1B. Download Windows, 2. User journey and four-stage Wizard, Profile resolution, Profiles, Security defaults, Source inspection model, Stage 1 — Windows Source (+3 more)

### Community 61 - "WindowsImageIndexInfo"
Cohesion: 0.22
Nodes (8): WindowsImageIndexInfo, Architecture, Description, Edition, Index, Name, SizeBytes, Version

### Community 62 - "MainViewModel"
Cohesion: 0.18
Nodes (10): BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured, ReadyToBuild, OutputOptions (+2 more)

### Community 63 - "NovaOS.Welcome/Models/BuildProject.cs"
Cohesion: 0.15
Nodes (11): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides, ConfigurationService (+3 more)

### Community 64 - "BuildConfigurationViewModel"
Cohesion: 0.14
Nodes (13): NovaProfile, Everyday, Gaming, GamingAndStreaming, NotSelected, BuildConfigurationViewModel, Get, IsEverydaySelected (+5 more)

### Community 65 - "NovaOS.ControlCenter"
Cohesion: 0.25
Nodes (8): net10.0-windows10.0.26100.0, NovaOS.ControlCenter, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231), Microsoft.Windows.SDK.BuildTools.WinApp (0.8.0), Microsoft.WindowsAppSDK (2.7.2), Microsoft.NET.Sdk

### Community 66 - "SystemInfoService"
Cohesion: 0.25
Nodes (8): A. Current Architecture, Build, Localization, MVVM & DI, Services, Styling, Views/Pages, ViewModelLocator

### Community 67 - "NovaOS.Welcome"
Cohesion: 0.25
Nodes (8): net10.0-windows10.0.26100.0, NovaOS.Welcome, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231), Microsoft.Windows.SDK.BuildTools.WinApp (0.8.0), Microsoft.WindowsAppSDK (2.7.2), Microsoft.NET.Sdk

### Community 68 - "WindowsSourceSelection"
Cohesion: 0.16
Nodes (5): INavigationService, Page, DashboardPage, ViewModel, WizardCompletionPage

### Community 69 - "ProjectStatus"
Cohesion: 0.07
Nodes (24): ActivityItem, Description, Icon, TimeAgo, BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName (+16 more)

### Community 70 - "IProjectService"
Cohesion: 0.29
Nodes (4): IProjectService, Current, Projects, WizardCompletionPage

### Community 71 - "BuildConfigurationPage"
Cohesion: 0.43
Nodes (3): Page, BuildConfigurationPage, ViewModel

### Community 72 - "BuildConfigInfo"
Cohesion: 0.22
Nodes (9): 4. Data model and manifests, BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256 (+1 more)

### Community 73 - "WindowsSourceSelection"
Cohesion: 0.22
Nodes (9): WindowsSourceSelection, Architecture, Edition, ImageInspectionStatus, IntegrityVerified, IsoPath, Language, Sha256 (+1 more)

### Community 74 - "INavigationService"
Cohesion: 0.16
Nodes (8): C. Technical Debt, MainWindow, ProjectStatus, LastModified, ProjectName, StatusText, TargetBuild, Version

### Community 75 - "BuildConfigInfo"
Cohesion: 0.40
Nodes (4): SettingsViewModel, Get, ResetConfigurationCommand, SelectProfileCommand

### Community 76 - "WindowsSourceSelection"
Cohesion: 0.25
Nodes (6): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled

### Community 77 - "ProjectStatus"
Cohesion: 0.25
Nodes (6): ProjectStatus, LastModified, ProjectName, StatusText, TargetBuild, Version

### Community 78 - "NovaConfiguration"
Cohesion: 0.29
Nodes (7): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides

### Community 79 - "Stage 3 — Build & Deployment"
Cohesion: 0.22
Nodes (9): WindowsSourceSelection, Architecture, Edition, ImageInspectionStatus, IntegrityVerified, IsoPath, Language, Sha256 (+1 more)

### Community 80 - "DriveInfoModel"
Cohesion: 0.29
Nodes (6): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent

### Community 81 - "SystemInfoService"
Cohesion: 0.52
Nodes (3): ISystemInfoService, SystemInfoService, MEMORYSTATUSEX

### Community 82 - "BuildConfigurationPage"
Cohesion: 0.18
Nodes (8): SettingsViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, LanguageComboBox, Page, SettingsPage, ComboBox

### Community 84 - "SettingState"
Cohesion: 0.25
Nodes (8): 3A. Offline Windows image pipeline, 3B. What can be customized offline, 3C. NØVA app integration into the image, 3D. Setup and branding, 3E. ISO creation, 3F. USB Creator, 3G. Install on This PC, Stage 3 — Build & Deployment

### Community 85 - "SystemInfoService"
Cohesion: 0.25
Nodes (7): Ecosystem lifecycle, Global product rules, How to use these documents, NØVA OS — Documentation Hub, Research and official references, Status vocabulary, Technology baseline and shared conventions

### Community 86 - "BuildIsoViewModel"
Cohesion: 0.25
Nodes (4): LanguageComboBox, Page, SettingsPage, ComboBox

### Community 87 - "NavigationGuardResult"
Cohesion: 0.33
Nodes (3): NavigationGuardResult, BlockingReason, CanNavigate

### Community 88 - "BuildConfigurationPage"
Cohesion: 0.18
Nodes (8): SettingsViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, LanguageComboBox, Page, SettingsPage, ComboBox

### Community 89 - "BuildIsoViewModel"
Cohesion: 0.33
Nodes (5): BuildIsoViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page

### Community 90 - "WindowsSourceViewModel"
Cohesion: 0.33
Nodes (5): WindowsSourceViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page

### Community 91 - "WindowsSourceViewModel"
Cohesion: 0.29
Nodes (6): Docs, Licensing, NØVA OS Builder, Prerequisites, Status, Tech stack

### Community 92 - "BuildConfigurationPage"
Cohesion: 0.29
Nodes (6): CommunityToolkit.Mvvm 8.4.2 — MIT, Exo 2 font — SIL Open Font License 1.1 (see Assets/Fonts/OFL.txt), Microsoft.Extensions.DependencyInjection 11.0.1 — MIT, Microsoft.Windows.SDK.BuildTools — Microsoft, Microsoft.WindowsAppSDK 2.7.2 — Microsoft Software License, Third-Party Notices

### Community 94 - "ProjectStatus"
Cohesion: 0.25
Nodes (7): SettingState, Applied, Configured, Default, Failed, PendingApplication, RequiresRestart

### Community 95 - "DriveInfoModel"
Cohesion: 0.29
Nodes (3): NavigationGuardResult, BlockingReason, CanNavigate

### Community 96 - "BackButton"
Cohesion: 0.40
Nodes (4): BackButton, CancelButton, NextButton, Button

### Community 97 - "Third-Party Notices"
Cohesion: 0.29
Nodes (7): SettingState, Applied, Configured, Default, Failed, PendingApplication, RequiresRestart

### Community 98 - "WindowsDownloadPage"
Cohesion: 0.40
Nodes (3): Page, WindowsDownloadPage, ViewModel

### Community 100 - "SettingState"
Cohesion: 0.33
Nodes (6): Development Workflow, MSIX Package, WinApp CLI, Windows App SDK, WinUI 3 App, WinUI Plugin

### Community 102 - "WinApp CLI"
Cohesion: 0.33
Nodes (3): NavigationGuardResult, BlockingReason, CanNavigate

### Community 104 - "BuildIsoPage"
Cohesion: 0.33
Nodes (5): BuildIsoViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page

### Community 105 - "NavigationGuardResult"
Cohesion: 0.33
Nodes (5): WindowsSourceViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page

### Community 106 - "DashboardPage"
Cohesion: 0.40
Nodes (4): Build, Development Guide, Prerequisites, Structure

### Community 108 - "DashboardPage"
Cohesion: 0.29
Nodes (7): Configuration Model (extend existing), D. Recommended Architecture for Redesign 1.0, Key Abstractions, Layering, Navigation, Project Model, ISystemInfoService

### Community 109 - "Frame"
Cohesion: 0.40
Nodes (4): Completed, Current, Future, Roadmap

### Community 110 - "MainPage.NavView_SelectionChanged"
Cohesion: 0.40
Nodes (5): ChecklistItem, Description, DescriptionKey, Title, TitleKey

### Community 111 - "ViewModelLocator.ViewModelLocator"
Cohesion: 0.32
Nodes (4): ILocalizationService, LocalizationService, ViewModelLocator, ViewModelLocator

### Community 112 - "Roadmap"
Cohesion: 0.40
Nodes (5): ChecklistItem, Description, DescriptionKey, Title, TitleKey

### Community 114 - "ChecklistItem"
Cohesion: 0.40
Nodes (5): ChecklistItem, Description, DescriptionKey, Title, TitleKey

### Community 115 - "LocalizationService"
Cohesion: 0.83
Nodes (4): Circle, Diagonal Cross, Lock Screen Logo, Square Frame

## Knowledge Gaps
- **693 isolated node(s):** `Id`, `DisplayName`, `Product`, `Version`, `Architecture` (+688 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 962 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **32 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `DashboardViewModel` connect `DashboardViewModel` to `HostSystemInfo`, `WindowsSourceSelection`, `RelayCommand`, `BuildConfigInfo`, `WindowsSourceSelection`, `ProjectStatus`, `WindowsSourceInspectionResult`, `ViewModelLocator.ViewModelLocator`, `NovaOS.Builder.ViewModels`, `ConfigurationSetting`, `Roadmap`, `NovaOS.Builder/Models/BuildProject.cs`, `NØVA OS`, `NovaOS.Welcome/Models/BuildProject.cs`?**
  _High betweenness centrality (0.085) - this node is a cross-community bridge._
- **Are the 7 inferred relationships involving `DashboardViewModel` (e.g. with `Architecture` and `DeleteProjectCommand`) actually correct?**
  _`DashboardViewModel` has 7 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Id`, `DisplayName`, `Product` to the rest of the system?**
  _693 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `TextBlock` be split into smaller, more focused modules?**
  _Cohesion score 0.052600818234950324 - nodes in this community are weakly interconnected._
- **Why does `BuildProject` connect `HostSystemInfo` to `RelayCommand`, `BuildConfigInfo`, `WindowsSourceSelection`, `HostSystemInfo`, `DateTime`, `NavigationService`, `Task`, `NovaProfile`, `NovaOS.Builder.Models`, `MainViewModel`?**
  _High betweenness centrality (0.077) - this node is a cross-community bridge._
- **Are the 6 inferred relationships involving `DashboardViewModel` (e.g. with `DeleteProjectCommand` and `Get`) actually correct?**
  _`DashboardViewModel` has 6 INFERRED edges - model-reasoned connections that need verification._
- **Should `App` be split into smaller, more focused modules?**
  _Cohesion score 0.1225071225071225 - nodes in this community are weakly interconnected._