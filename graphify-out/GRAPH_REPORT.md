# Graph Report - NOVA-OS  (2026-12-13)

## Corpus Check
- 171 files · ~70,857 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 33 file(s) not represented in the graph (top: .resw 9, (none) 7, .ico 3)

## Summary
- 1923 nodes · 3282 edges · 150 communities (116 shown, 34 thin omitted)
- Extraction: 91% EXTRACTED · 9% INFERRED · 0% AMBIGUOUS · INFERRED: 306 edges (avg confidence: 0.82)
- Token cost: 120 input · 240 output

## Graph Freshness
- Built from commit: `54ce20de`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- TextBlock
- App
- HostSystemInfo
- DashboardViewModel
- DashboardViewModel
- DashboardViewModel
- system_text_json_serialization
- NOVA_CONTROL_CENTER.md
- BuildProject
- HostSystemInfo
- NavigationService
- IProjectService
- WindowsSourceInspectionResult
- Task
- BuildProject
- NavigationService
- NovaConfiguration
- NOVA_WELCOME.md
- BuildProject
- BuildWizardPage
- microsoft_ui_xaml_controls
- SystemInfoService
- A. Current Architecture
- BuildWizardPage
- NovaOS.Builder
- microsoft_ui_xaml
- WindowsSourceInspectionResult
- NØVA OS
- NØVA OS Builder — Redesign 1.0 Phase A: Architecture Audit Report
- Page
- RoutedEventArgs
- BuildConfigurationViewModel
- NovaConfiguration
- BuildManifest
- WindowsDownloadOption
- NavigationService
- NØVA OS Builder — Project Status
- Models
- NOVA_OS_BUILDER.md
- Page
- BuildConfigurationViewModel
- App
- NovaProfile
- RoutedEventArgs
- DownloadProgress
- NavigationParameters
- Page
- NovaOS.Builder.ViewModels
- ConfigurationSetting
- WindowsSourceSelection
- WindowsDownloadViewModel
- NovaProfile
- Page
- WindowsSourceInfo
- List
- 2. User journey and four-stage Wizard
- ObservableCollection
- NovaOS.Builder/Models/BuildProject.cs
- BuildConfigurationViewModel
- WindowsSourceModels.cs
- ConfigurationSetting
- MainViewModel
- NovaConfiguration
- BuildConfigurationViewModel
- NovaOS.ControlCenter
- SystemInfoService
- NovaOS.Welcome
- ViewModelLocator.ViewModelLocator
- WindowsSourceInfo
- Page
- NovaProfile
- BuildConfigInfo
- WindowsSourceSelection
- INavigationService
- BuildProject
- WindowsSourceSelection
- ProjectStatus
- MainViewModel.NavigateTo
- Stage 3 — Build & Deployment
- DriveInfoModel
- SystemInfoService
- BuildConfigurationPage
- INavigationService
- SystemInfoService
- BuildIsoViewModel
- ILocalizationService
- BuildConfigurationPage
- BuildIsoViewModel
- WindowsSourceViewModel
- WindowsSourceViewModel
- BuildConfigurationPage
- NovaOS.Welcome/Models/BuildProject.cs
- ProjectStatus
- BuildManifest
- App.OnLaunched
- App.OnLaunched
- WindowsSourceSelection
- SettingState
- BuildConfigInfo
- ProjectStatus
- NavigationService
- BuildIsoPage
- NavigationGuardResult
- DashboardPage
- NovaProfile
- Frame
- MainPage.NavView_SelectionChanged
- IProjectService
- Roadmap
- BuildManifest
- ChecklistItem
- LocalizationService
- WindowsImageIndexInfo
- DriveInfoModel
- Square150x150Logo.scale-200.png
- App
- NovaOS.Builder/App.xaml
- KNOWN_ISSUES.md
- NovaOS.Builder/Styles/ThemeResources.xaml
- NovaOS.ControlCenter/Styles/ThemeResources.xaml
- assets
- logo
- Square44x44Logo.targetsize-48_altform-lightunplated
- diagonal X cross
- WindowsSourceInfo
- SettingState
- BuildProjectStatus
- NavigationGuardResult
- App
- IConfigurationService
- Window
- App.OnLaunched
- Window

## God Nodes (most connected - your core abstractions)
1. `DashboardViewModel` - 54 edges
2. `DashboardViewModel` - 53 edges
3. `DashboardViewModel` - 53 edges
4. `BuildProject` - 33 edges
5. `BuildProject` - 32 edges
6. `BuildProject` - 32 edges
7. `HostSystemInfo` - 32 edges
8. `HostSystemInfo` - 32 edges
9. `HostSystemInfo` - 32 edges
10. `WindowsSourceViewModel` - 31 edges

## Surprising Connections (you probably didn't know these)
- `Core services/interfaces` --references--> `IProjectService`  [INFERRED]
  NovaOS.Builder/Documentation/Vision/NOVA_OS_BUILDER.md → NovaOS.Builder/Services/IProjectService.cs
- `4. Data model and manifests` --references--> `BuildManifest`  [INFERRED]
  NovaOS.Builder/Documentation/Vision/NOVA_OS_BUILDER.md → NovaOS.Builder/Models/BuildProject.cs
- `4. Data model and manifests` --references--> `BuildProject`  [INFERRED]
  NovaOS.Builder/Documentation/Vision/NOVA_OS_BUILDER.md → NovaOS.Builder/Models/BuildProject.cs
- `Architecture` --references--> `DashboardViewModel`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/ViewModels/DashboardViewModel.cs
- `Architecture` --references--> `WindowsSourceInfo`  [INFERRED]
  NovaOS.Builder/Documentation/PROJECT_ARCHITECTURE.md → NovaOS.Builder/Models/WindowsSourceInfo.cs

## Import Cycles
- None detected.

## Communities (150 total, 34 thin omitted)

### Community 0 - "TextBlock"
Cohesion: 0.18
Nodes (17): TextBlock, EditionArchText, IntegrityText, OutputText, Page, ProfileText, ProjectNameText, ReadinessText (+9 more)

### Community 1 - "App"
Cohesion: 0.19
Nodes (6): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, BuildWizardPage

### Community 2 - "HostSystemInfo"
Cohesion: 0.06
Nodes (37): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent, HostSystemInfo, ActivationStatus (+29 more)

### Community 3 - "DashboardViewModel"
Cohesion: 0.07
Nodes (28): HostSystemInfo, ActivationStatus, Architecture, AvailableRamBytes, BiosManufacturer, BiosVersion, CpuModel, CpuUsagePercent (+20 more)

### Community 4 - "DashboardViewModel"
Cohesion: 0.06
Nodes (28): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+20 more)

### Community 5 - "DashboardViewModel"
Cohesion: 0.06
Nodes (29): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+21 more)

### Community 6 - "system_text_json_serialization"
Cohesion: 0.16
Nodes (6): BuildProjectJsonContext, NovaConfigurationJsonContext, BuildProjectJsonContext, NovaConfigurationJsonContext, BuildProjectJsonContext, NovaConfigurationJsonContext

### Community 7 - "NOVA_CONTROL_CENTER.md"
Cohesion: 0.07
Nodes (29): TweakApplicationTarget, OfflineImage, PostInstall, TweakCategory, Branding, Compatibility, Debloat, Gaming (+21 more)

### Community 8 - "BuildProject"
Cohesion: 0.10
Nodes (20): BuildProject, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt, Name (+12 more)

### Community 9 - "HostSystemInfo"
Cohesion: 0.06
Nodes (28): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+20 more)

### Community 10 - "NavigationService"
Cohesion: 0.18
Nodes (3): NovaOS.ControlCenter.Converters, NovaOS.Welcome.Converters, NovaOS.Builder.Converters

### Community 11 - "IProjectService"
Cohesion: 0.10
Nodes (10): BoolToVisibilityConverter, InverseBoolConverter, SelectedCardBackgroundConverter, SelectedCardBorderBrushConverter, BoolToVisibilityConverter, SelectedCardBackgroundConverter, SelectedCardBorderBrushConverter, BoolToVisibilityConverter (+2 more)

### Community 12 - "WindowsSourceInspectionResult"
Cohesion: 0.09
Nodes (21): BuildProject, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt, Name (+13 more)

### Community 13 - "Task"
Cohesion: 0.09
Nodes (19): WindowsSourceViewModel, Architecture, BrowseCommand, Build, ChecksumStatus, Editions, Get, InspectCommand (+11 more)

### Community 14 - "BuildProject"
Cohesion: 0.07
Nodes (28): 10. Data, persistence and history, 11. Localization and design, 12. Security and privacy, 13. Testing, 14. Graphify and development workflow, 15. Open decisions, 1. Mission, 2. Product goals (+20 more)

### Community 15 - "NavigationService"
Cohesion: 0.06
Nodes (23): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, NavigationView, INavigationService (+15 more)

### Community 16 - "NovaConfiguration"
Cohesion: 0.07
Nodes (28): HostSystemInfo, ActivationStatus, Architecture, AvailableRamBytes, BiosManufacturer, BiosVersion, CpuModel, CpuUsagePercent (+20 more)

### Community 17 - "NOVA_WELCOME.md"
Cohesion: 0.16
Nodes (10): BuildIsoViewModel, Error, IsBuilding, OutputDirectory, OutputFileName, OutputPath, OutputSha256, Progress (+2 more)

### Community 18 - "BuildProject"
Cohesion: 0.10
Nodes (20): BuildProject, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt, Name (+12 more)

### Community 19 - "BuildWizardPage"
Cohesion: 0.08
Nodes (25): 10. Handoff to Control Center, 11. Technical architecture, 12. Frameworks, libraries and tools, 13. UI, accessibility and localization, 14. Security and reliability, 15. Testing strategy, 16. Graphify and development workflow, 17. Open decisions and prototypes (+17 more)

### Community 20 - "microsoft_ui_xaml_controls"
Cohesion: 0.18
Nodes (4): NovaOS.Builder.Views, NovaOS.Builder.ViewModels, NovaOS.Welcome.Views, NovaOS.Builder

### Community 22 - "A. Current Architecture"
Cohesion: 0.09
Nodes (22): Aktuální stav vývoje, Běžné používání, Ekosystém NØVA, Gaming, Gaming & Streaming, Licence, NØVA Builder, NØVA Control Center (+14 more)

### Community 23 - "BuildWizardPage"
Cohesion: 0.15
Nodes (7): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, Tagline, BuildWizardPage

### Community 24 - "NovaOS.Builder"
Cohesion: 0.20
Nodes (9): net10.0, net10.0-windows10.0.26100.0, NovaOS.Builder, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231), Microsoft.Windows.SDK.BuildTools.WinApp (0.8.0), Microsoft.WindowsAppSDK (2.7.2) (+1 more)

### Community 25 - "microsoft_ui_xaml"
Cohesion: 0.09
Nodes (21): Current development status, Design identity, Everyday, Gaming, Gaming & Streaming, Genuine Windows media and licensing, License, NØVA Builder (+13 more)

### Community 26 - "WindowsSourceInspectionResult"
Cohesion: 0.10
Nodes (21): WindowsImageIndexInfo, Architecture, Description, Edition, Index, Name, SizeBytes, Version (+13 more)

### Community 27 - "NØVA OS"
Cohesion: 0.21
Nodes (6): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, BuildWizardPage

### Community 28 - "NØVA OS Builder — Redesign 1.0 Phase A: Architecture Audit Report"
Cohesion: 0.21
Nodes (4): NovaOS.Welcome.ViewModels, NovaOS.Welcome.Services, NovaOS.Welcome, NovaOS.Welcome.Models

### Community 29 - "Page"
Cohesion: 0.13
Nodes (14): BackButton, CancelButton, NextButton, Page, Step01Label, Step02Label, Step03Label, Step04Label (+6 more)

### Community 30 - "RoutedEventArgs"
Cohesion: 0.18
Nodes (3): Page, BuildIsoPage, ViewModel

### Community 31 - "BuildConfigurationViewModel"
Cohesion: 0.07
Nodes (29): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides, NovaProfile (+21 more)

### Community 33 - "BuildManifest"
Cohesion: 0.25
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 34 - "WindowsDownloadOption"
Cohesion: 0.11
Nodes (17): WindowsDownloadInfo, DownloadUrl, ExpiresUtc, FileName, Sha256, SizeBytes, WindowsDownloadOption, Architecture (+9 more)

### Community 35 - "NavigationService"
Cohesion: 0.06
Nodes (23): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, NavigationView, INavigationService (+15 more)

### Community 36 - "NØVA OS Builder — Project Status"
Cohesion: 0.33
Nodes (5): Build status, Current Milestone, Non-functional by design, NØVA OS Builder — Project Status, Partial / Placeholder

### Community 38 - "Models"
Cohesion: 0.18
Nodes (10): Models, ActivityItem, Description, Icon, TimeAgo, ProfileDefinition, Name, Profile (+2 more)

### Community 39 - "NOVA_OS_BUILDER.md"
Cohesion: 0.06
Nodes (34): 10. Phased roadmap, 11. Official references, 1.1 Responsibility boundary, 1. Mission and product definition, 1A. Use local ISO, 1B. Download Windows, 2. User journey and four-stage Wizard, 3. Application architecture (+26 more)

### Community 40 - "Page"
Cohesion: 0.16
Nodes (15): BackButton, CancelButton, NextButton, Page, Step01Label, Step02Label, Step03Label, Step04Label (+7 more)

### Community 41 - "BuildConfigurationViewModel"
Cohesion: 0.11
Nodes (14): BuildConfigurationViewModel, IsEverydaySelected, IsGamingSelected, IsGamingStreamingSelected, SelectedProfile, Page, BuildConfigurationPage, ViewModel (+6 more)

### Community 42 - "App"
Cohesion: 0.29
Nodes (5): Application, App, DispatcherQueue, Window, WindowHandle

### Community 43 - "NovaProfile"
Cohesion: 0.21
Nodes (8): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, NavigationView, MainViewModel

### Community 44 - "RoutedEventArgs"
Cohesion: 0.21
Nodes (8): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled, IProjectDataService, ProjectDataService

### Community 45 - "DownloadProgress"
Cohesion: 0.16
Nodes (7): DownloadProgress, BytesReceived, Eta, Percent, SpeedBytesPerSec, TotalBytes, WindowsImageInspector

### Community 46 - "NavigationParameters"
Cohesion: 0.21
Nodes (7): NavigationExtensions, NavigationGuard, NavigationParameters, NavigationRoute, BuildWizard, Dashboard, Settings

### Community 47 - "Page"
Cohesion: 0.23
Nodes (9): EditionArchText, IntegrityText, OutputText, Page, ProfileText, ProjectNameText, ReadinessText, SourceText (+1 more)

### Community 48 - "NovaOS.Builder.ViewModels"
Cohesion: 0.25
Nodes (6): WindowsSourceInfo, Architecture, ChecksumStatus, Edition, IsLoaded, SourcePath

### Community 49 - "ConfigurationSetting"
Cohesion: 0.21
Nodes (6): NovaOS.ControlCenter.Models, NovaOS.ControlCenter.Views, NovaOS.ControlCenter, NovaOS.ControlCenter.Services, NovaOS.ControlCenter.ViewModels, BuildIsoPage

### Community 50 - "WindowsSourceSelection"
Cohesion: 0.17
Nodes (12): WindowsSourceSelection, Architecture, ChecksumCalculated, Edition, ImageIndexes, ImageInspectionStatus, IsoPath, Language (+4 more)

### Community 51 - "WindowsDownloadViewModel"
Cohesion: 0.10
Nodes (17): IWindowsImageInspector, WindowsDownloadViewModel, CancelCommand, DestinationPath, DownloadCommand, EtaText, Get, IsDownloading (+9 more)

### Community 52 - "NovaProfile"
Cohesion: 0.12
Nodes (16): Architecture, Implemented, Entry & Lifecycle, Key Abstractions, NovaConfiguration, HasCustomOverrides, IsApplied, LastModified (+8 more)

### Community 53 - "Page"
Cohesion: 0.16
Nodes (15): BackButton, CancelButton, NextButton, Page, Step01Label, Step02Label, Step03Label, Step04Label (+7 more)

### Community 54 - "WindowsSourceInfo"
Cohesion: 0.17
Nodes (12): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+4 more)

### Community 55 - "List"
Cohesion: 0.33
Nodes (5): ProfileDefinition, Name, Profile, Purpose, SettingKeys

### Community 56 - "2. User journey and four-stage Wizard"
Cohesion: 0.11
Nodes (19): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+11 more)

### Community 57 - "ObservableCollection"
Cohesion: 0.25
Nodes (4): ActivityItem, Description, Icon, TimeAgo

### Community 58 - "NovaOS.Builder/Models/BuildProject.cs"
Cohesion: 0.27
Nodes (6): ActivityItem, Description, Icon, TimeAgo, IProjectDataService, ProjectDataService

### Community 59 - "BuildConfigurationViewModel"
Cohesion: 0.12
Nodes (15): Audit Verdict, B. Existing Functionality, Build Wizard (guided flow), E. Navigation Proposal, F. Data Architecture, G. Implementation Roadmap (Redesign 1.0 phases), H. Risks & Dependencies, I. Preservation Plan (must keep during redesign) (+7 more)

### Community 60 - "WindowsSourceModels.cs"
Cohesion: 0.20
Nodes (9): NovaOS.Shared.Contracts, OutputOptions, OutputDirectory, OutputFileName, WizardStep, BuildIso, Completion, SystemConfiguration (+1 more)

### Community 61 - "ConfigurationSetting"
Cohesion: 0.17
Nodes (12): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+4 more)

### Community 62 - "MainViewModel"
Cohesion: 0.29
Nodes (7): BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured, ReadyToBuild

### Community 63 - "NovaConfiguration"
Cohesion: 0.18
Nodes (9): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides, ConfigurationService (+1 more)

### Community 64 - "BuildConfigurationViewModel"
Cohesion: 0.20
Nodes (8): BuildConfigurationViewModel, Get, IsEverydaySelected, IsGamingSelected, IsGamingStreamingSelected, ResetConfigurationCommand, SelectedProfile, SelectProfileCommand

### Community 65 - "NovaOS.ControlCenter"
Cohesion: 0.25
Nodes (8): net10.0-windows10.0.26100.0, NovaOS.ControlCenter, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231), Microsoft.Windows.SDK.BuildTools.WinApp (0.8.0), Microsoft.WindowsAppSDK (2.7.2), Microsoft.NET.Sdk

### Community 66 - "SystemInfoService"
Cohesion: 0.18
Nodes (10): A. Current Architecture, Build, Localization, MVVM & DI, Services, Styling, Views/Pages, ViewModelLocator (+2 more)

### Community 67 - "NovaOS.Welcome"
Cohesion: 0.25
Nodes (8): net10.0-windows10.0.26100.0, NovaOS.Welcome, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231), Microsoft.Windows.SDK.BuildTools.WinApp (0.8.0), Microsoft.WindowsAppSDK (2.7.2), Microsoft.NET.Sdk

### Community 68 - "ViewModelLocator.ViewModelLocator"
Cohesion: 0.43
Nodes (3): ILocalizationService, LocalizationService, Tagline

### Community 69 - "WindowsSourceInfo"
Cohesion: 0.17
Nodes (10): WindowsSourceInfo, Architecture, ChecksumStatus, Edition, IsLoaded, SourcePath, ILocalizationService, LocalizationService (+2 more)

### Community 70 - "Page"
Cohesion: 0.29
Nodes (3): WizardCompletionPage, WizardCompletionPage, WizardCompletionPage

### Community 71 - "NovaProfile"
Cohesion: 0.33
Nodes (5): NovaProfile, Everyday, Gaming, GamingAndStreaming, NotSelected

### Community 72 - "BuildConfigInfo"
Cohesion: 0.25
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 73 - "WindowsSourceSelection"
Cohesion: 0.17
Nodes (12): WindowsSourceSelection, Architecture, ChecksumCalculated, Edition, ImageIndexes, ImageInspectionStatus, IsoPath, Language (+4 more)

### Community 74 - "INavigationService"
Cohesion: 0.25
Nodes (6): ProjectStatus, LastModified, ProjectName, StatusText, TargetBuild, Version

### Community 75 - "BuildProject"
Cohesion: 0.20
Nodes (10): BuildProject, CreatedAt, CurrentStep, History, Id, ModifiedAt, Name, Output (+2 more)

### Community 76 - "WindowsSourceSelection"
Cohesion: 0.25
Nodes (6): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled

### Community 77 - "ProjectStatus"
Cohesion: 0.25
Nodes (6): ProjectStatus, LastModified, ProjectName, StatusText, TargetBuild, Version

### Community 79 - "Stage 3 — Build & Deployment"
Cohesion: 0.20
Nodes (10): WindowsSourceSelection, Architecture, ChecksumCalculated, Edition, ImageInspectionStatus, IsoPath, Language, Sha256 (+2 more)

### Community 80 - "DriveInfoModel"
Cohesion: 0.29
Nodes (6): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent

### Community 81 - "SystemInfoService"
Cohesion: 0.52
Nodes (3): ISystemInfoService, SystemInfoService, MEMORYSTATUSEX

### Community 82 - "BuildConfigurationPage"
Cohesion: 0.17
Nodes (8): SettingsViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, LanguageComboBox, Page, SettingsPage, ComboBox

### Community 84 - "INavigationService"
Cohesion: 0.33
Nodes (4): INavigationService, Page, DashboardPage, ViewModel

### Community 85 - "SystemInfoService"
Cohesion: 0.25
Nodes (7): Ecosystem lifecycle, Global product rules, How to use these documents, NØVA OS — Documentation Hub, Research and official references, Status vocabulary, Technology baseline and shared conventions

### Community 86 - "BuildIsoViewModel"
Cohesion: 0.25
Nodes (5): SettingsViewModel, LanguageComboBox, Page, SettingsPage, ComboBox

### Community 88 - "BuildConfigurationPage"
Cohesion: 0.18
Nodes (8): SettingsViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, LanguageComboBox, Page, SettingsPage, ComboBox

### Community 89 - "BuildIsoViewModel"
Cohesion: 0.25
Nodes (6): BuildIsoViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, BuildIsoPage

### Community 90 - "WindowsSourceViewModel"
Cohesion: 0.25
Nodes (6): WindowsSourceViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, WindowsSourcePage

### Community 91 - "WindowsSourceViewModel"
Cohesion: 0.29
Nodes (6): Docs, Licensing, NØVA OS Builder, Prerequisites, Status, Tech stack

### Community 92 - "BuildConfigurationPage"
Cohesion: 0.29
Nodes (6): CommunityToolkit.Mvvm 8.4.2 — MIT, Exo 2 font — SIL Open Font License 1.1 (see Assets/Fonts/OFL.txt), Microsoft.Extensions.DependencyInjection 11.0.1 — MIT, Microsoft.Windows.SDK.BuildTools — Microsoft, Microsoft.WindowsAppSDK 2.7.2 — Microsoft Software License, Third-Party Notices

### Community 93 - "NovaOS.Welcome/Models/BuildProject.cs"
Cohesion: 0.29
Nodes (7): BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured, ReadyToBuild

### Community 94 - "ProjectStatus"
Cohesion: 0.25
Nodes (7): SettingState, Applied, Configured, Default, Failed, PendingApplication, RequiresRestart

### Community 95 - "BuildManifest"
Cohesion: 0.25
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 96 - "App.OnLaunched"
Cohesion: 0.33
Nodes (5): AppTitleBar, RootFrame, Window, Frame, TitleBar

### Community 98 - "WindowsSourceSelection"
Cohesion: 0.20
Nodes (10): WindowsSourceSelection, Architecture, ChecksumCalculated, Edition, ImageInspectionStatus, IsoPath, Language, Sha256 (+2 more)

### Community 100 - "SettingState"
Cohesion: 0.33
Nodes (6): Development Workflow, MSIX Package, WinApp CLI, Windows App SDK, WinUI 3 App, WinUI Plugin

### Community 101 - "BuildConfigInfo"
Cohesion: 0.25
Nodes (6): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled

### Community 102 - "ProjectStatus"
Cohesion: 0.25
Nodes (6): ProjectStatus, LastModified, ProjectName, StatusText, TargetBuild, Version

### Community 104 - "BuildIsoPage"
Cohesion: 0.33
Nodes (5): BuildIsoViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page

### Community 105 - "NavigationGuardResult"
Cohesion: 0.22
Nodes (6): WindowsSourceViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, WindowsSourcePage

### Community 106 - "DashboardPage"
Cohesion: 0.40
Nodes (4): Build, Development Guide, Prerequisites, Structure

### Community 108 - "NovaProfile"
Cohesion: 0.20
Nodes (10): Configuration Model (extend existing), D. Recommended Architecture for Redesign 1.0, Layering, Navigation, Project Model, NovaProfile, Everyday, Gaming (+2 more)

### Community 109 - "Frame"
Cohesion: 0.40
Nodes (4): Completed, Current, Future, Roadmap

### Community 110 - "MainPage.NavView_SelectionChanged"
Cohesion: 0.29
Nodes (6): ChecklistItem, Description, DescriptionKey, Title, TitleKey, BuildIsoViewModel

### Community 111 - "IProjectService"
Cohesion: 0.15
Nodes (6): IProjectService, Current, Projects, ProjectService, Current, Projects

### Community 112 - "Roadmap"
Cohesion: 0.40
Nodes (5): ChecklistItem, Description, DescriptionKey, Title, TitleKey

### Community 113 - "BuildManifest"
Cohesion: 0.22
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 114 - "ChecklistItem"
Cohesion: 0.40
Nodes (5): ChecklistItem, Description, DescriptionKey, Title, TitleKey

### Community 115 - "LocalizationService"
Cohesion: 0.83
Nodes (4): Circle, Diagonal Cross, Lock Screen Logo, Square Frame

### Community 117 - "WindowsImageIndexInfo"
Cohesion: 0.25
Nodes (8): WindowsImageIndexInfo, Architecture, Description, Edition, Index, Name, SizeBytes, Version

### Community 118 - "DriveInfoModel"
Cohesion: 0.29
Nodes (6): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent

### Community 120 - "App"
Cohesion: 0.25
Nodes (5): Application, App, DispatcherQueue, Window, WindowHandle

### Community 138 - "WindowsSourceInfo"
Cohesion: 0.29
Nodes (6): WindowsSourceInfo, Architecture, ChecksumStatus, Edition, IsLoaded, SourcePath

### Community 139 - "SettingState"
Cohesion: 0.29
Nodes (7): SettingState, Applied, Configured, Default, Failed, PendingApplication, RequiresRestart

### Community 140 - "BuildProjectStatus"
Cohesion: 0.29
Nodes (7): BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured, ReadyToBuild

### Community 141 - "NavigationGuardResult"
Cohesion: 0.33
Nodes (3): NavigationGuardResult, BlockingReason, CanNavigate

### Community 142 - "App"
Cohesion: 0.25
Nodes (5): Application, App, DispatcherQueue, Window, WindowHandle

### Community 144 - "Window"
Cohesion: 0.33
Nodes (5): AppTitleBar, RootFrame, Window, Frame, TitleBar

### Community 146 - "Window"
Cohesion: 0.33
Nodes (5): AppTitleBar, RootFrame, Window, Frame, TitleBar

## Knowledge Gaps
- **734 isolated node(s):** `NotConfigured`, `Configured`, `ReadyToBuild`, `BuildInProgress`, `BuildCompleted` (+729 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1005 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **34 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `BuildProject` connect `WindowsSourceInspectionResult` to `BuildManifest`, `WindowsSourceSelection`, `DashboardViewModel`, `RelayCommand`, `IProjectService`, `BuildManifest`, `List`, `NØVA OS`?**
  _High betweenness centrality (0.067) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `DashboardViewModel` (e.g. with `Architecture` and `Page`) actually correct?**
  _`DashboardViewModel` has 2 INFERRED edges - model-reasoned connections that need verification._
- **What connects `NotConfigured`, `Configured`, `ReadyToBuild` to the rest of the system?**
  _734 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `HostSystemInfo` be split into smaller, more focused modules?**
  _Cohesion score 0.05537098560354374 - nodes in this community are weakly interconnected._
- **Why does `DashboardViewModel` connect `HostSystemInfo` to `NovaConfiguration`, `DashboardViewModel`, `DashboardViewModel`, `Page`, `RelayCommand`, `BuildProject`, `RoutedEventArgs`, `MainPage.NavView_SelectionChanged`, `WindowsSourceInfo`, `NovaProfile`, `BuildWizardPage`, `INavigationService`, `ILocalizationService`, `ObservableCollection`?**
  _High betweenness centrality (0.064) - this node is a cross-community bridge._
- **Should `DashboardViewModel` be split into smaller, more focused modules?**
  _Cohesion score 0.07142857142857142 - nodes in this community are weakly interconnected._
- **Why does `BuildProject` connect `BuildProject` to `NovaConfiguration`, `RelayCommand`, `NOVA_OS_BUILDER.md`, `BuildConfigInfo`, `WindowsSourceSelection`, `HostSystemInfo`, `WindowsSourceInspectionResult`, `BuildManifest`, `BuildWizardPage`, `List`, `MainViewModel`?**
  _High betweenness centrality (0.059) - this node is a cross-community bridge._