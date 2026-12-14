# Graph Report - enable-windows-targeting  (2026-12-15)

## Corpus Check
- cluster-only mode — file stats not available

## Summary
- 2386 nodes · 5046 edges · 130 communities (117 shown, 13 thin omitted)
- Extraction: 89% EXTRACTED · 11% INFERRED · 0% AMBIGUOUS · INFERRED: 567 edges (avg confidence: 0.79)
- Token cost: 25,163 input · 3,460 output

## Graph Freshness
- Built from commit: `fbc8dcb6`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- FIDO Integrity Verification
- Dashboard & Branding UI
- App Startup & Windowing
- Project Management
- Activity & Welcome Phases
- Build Project Model
- UI Namespaces & XAML
- System Info & Downloads
- Build & Welcome Services
- XAML Value Converters
- Wizard Navigation & Steps
- Dashboard View Model
- Dashboard View Model
- Control Center View Model
- Profile Definitions
- Dashboard View Model
- Windows Source Wizard
- Tweak Definitions
- Wizard Steps & Localization
- App Services & ViewModels
- Build Frameworks & Packages
- Navigation & Project Services
- Navigation Service
- Windows Download View Model
- Build Progress Model
- Build Manifest & ISO
- Host System Info
- Host System Info
- Host System Info
- Build & Product Models
- Build Pipeline Base
- Control Center Config
- CI Workflow
- Windows Source View Model
- Theme Resources
- Windows Source Models
- Build Wizard Page
- Tests & ViewModels
- Welcome App Services
- Build Pipeline Tests
- Welcome Navigation
- JSON Serialization Contexts
- Navigation & Dashboard
- Control Center Navigation
- Build Config & Source Info
- Configuration Service
- Wizard Step State
- FIDO PowerShell Script
- Configuration Settings
- Configuration Settings
- Configuration Settings
- Build Context & Steps
- ISO Download Result
- Builder Theme Resources
- Builder Configuration
- Welcome Activity & Status
- Configuration Model
- Control Center Main Page
- Nova Profile Selection
- Nova Profile Selection
- Nova Profile Selection
- Welcome Theme Resources
- Control Center Navigation & Dashboard
- Welcome Main Page
- Settings & Checklist
- Welcome Navigation & Dashboard
- Build Step Factory
- Build Context
- Windows Download Page
- System Info Service
- Welcome System Info
- Build Wizard Page
- Windows Source Inspection
- Wizard Step Base
- Builder Main Page
- Control Center Settings
- Welcome Settings
- Branding Options
- Windows Download Options
- Download Workflow State
- ISO Download Tests
- Pipeline Validation
- Completion Wizard Step
- Wizard Step Interface
- Builder Project Status
- Builder Settings
- Control Center Project Status
- Welcome Build Config
- Welcome Windows Source
- System Info P/Invoke
- Visual State Groups
- System Config Wizard Step
- Build Manifest
- Control Center Build ISO
- Control Center Windows Source
- Control Center Build Config
- Build Manifest
- Welcome Build ISO
- Welcome Windows Source
- Windows Download Metadata
- Build Project Status
- System Drive Info
- Download Progress
- Build Configuration Page
- Build ISO Page
- Build Project Status
- System Drive Info
- Build Project Status
- Build Configuration Page
- Build Wizard Steps
- Windows Image Inspector
- Branding Scale Transform
- Delayed Build Step
- Failing Build Step
- Navigation Guard Result
- Localization Service
- Navigation Guard Result
- Windows Language Option
- Profile Definition
- Checklist Item
- Profile Definition
- Localization Resources
- Scrollable Content
- Content Presenter

## God Nodes (most connected - your core abstractions)
1. `WindowsSourceWizardStep` - 63 edges
2. `DashboardViewModel` - 59 edges
3. `DashboardViewModel` - 58 edges
4. `DashboardViewModel` - 58 edges
5. `BuildProject` - 53 edges
6. `NovaOS.Builder.Services` - 50 edges
7. `WindowsDownloadViewModel` - 48 edges
8. `NovaOS.Builder.Models` - 40 edges
9. `ControlCenterViewModel` - 39 edges
10. `HostSystemInfo` - 39 edges

## Surprising Connections (you probably didn't know these)
- `Determinate` --references--> `VisualState`  [EXTRACTED]
  NovaOS.Welcome/Styles/ThemeResources.xaml → NovaOS.Builder/Views/DashboardPage.xaml
- `Disabled` --references--> `VisualState`  [EXTRACTED]
  NovaOS.Welcome/Styles/ThemeResources.xaml → NovaOS.Builder/Views/DashboardPage.xaml
- `Focused` --references--> `VisualState`  [EXTRACTED]
  NovaOS.Welcome/Styles/ThemeResources.xaml → NovaOS.Builder/Views/DashboardPage.xaml
- `PointerOver` --references--> `VisualState`  [EXTRACTED]
  NovaOS.Welcome/Styles/ThemeResources.xaml → NovaOS.Builder/Views/DashboardPage.xaml
- `Pressed` --references--> `VisualState`  [EXTRACTED]
  NovaOS.Welcome/Styles/ThemeResources.xaml → NovaOS.Builder/Views/DashboardPage.xaml

## Import Cycles
- None detected.

## Communities (130 total, 13 thin omitted)

### Community 0 - "FIDO Integrity Verification"
Cohesion: 0.06
Nodes (42): DefaultFidoIntegrityVerifier, TrustedHash, DefaultFidoProcessRunner, FidoOptions, PinnedVersion, PowerShellPath, ScriptPath, SourceCommit (+34 more)

### Community 1 - "Dashboard & Branding UI"
Cohesion: 0.05
Nodes (54): BrandingAnimationLeft, BrandingAnimationRight, BrandingButtons, BrandingIntro, BrandingTagline, BrandingTitle, Loaded, Page (+46 more)

### Community 2 - "App Startup & Windowing"
Cohesion: 0.05
Nodes (31): Application, App, DispatcherQueue, Window, WindowHandle, AppTitleBar, RootFrame, Window (+23 more)

### Community 3 - "Project Management"
Cohesion: 0.07
Nodes (17): BuildProject, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt, Name (+9 more)

### Community 4 - "Activity & Welcome Phases"
Cohesion: 0.05
Nodes (34): ActivityItem, Description, Icon, TimeAgo, ActivityItem, Description, Icon, TimeAgo (+26 more)

### Community 5 - "Build Project Model"
Cohesion: 0.07
Nodes (18): BuildProject, Branding, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt (+10 more)

### Community 6 - "UI Namespaces & XAML"
Cohesion: 0.11
Nodes (7): NovaOS.Builder.Views, NovaOS.Builder.ViewModels, NovaOS.Welcome.ViewModels.Welcome, NovaOS.Builder, NovaOS.ControlCenter.Converters, NovaOS.Welcome.Converters, NovaOS.Builder.Converters

### Community 7 - "System Info & Downloads"
Cohesion: 0.10
Nodes (13): IWindowsDownloadProvider, WindowsDownloadProvider, BuildIsoWizardStep, Error, IsBuilding, OutputDirectory, OutputFileName, OutputPath (+5 more)

### Community 8 - "Build & Welcome Services"
Cohesion: 0.10
Nodes (3): IWelcomeService, PopularApp, WelcomeService

### Community 9 - "XAML Value Converters"
Cohesion: 0.09
Nodes (12): BoolToAccentVioletGlowConverter, BoolToVisibilityConverter, InverseBoolConverter, SelectedCardBackgroundConverter, SelectedCardBorderBrushConverter, BoolToVisibilityConverter, SelectedCardBackgroundConverter, SelectedCardBorderBrushConverter (+4 more)

### Community 10 - "Wizard Navigation & Steps"
Cohesion: 0.14
Nodes (6): BloatwareItem, ISystemMonitorService, StartupItem, SystemHealthSnapshot, TweakDrift, SystemMonitorService

### Community 11 - "Dashboard View Model"
Cohesion: 0.06
Nodes (33): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+25 more)

### Community 12 - "Dashboard View Model"
Cohesion: 0.06
Nodes (33): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+25 more)

### Community 13 - "Control Center View Model"
Cohesion: 0.08
Nodes (25): DisableStartupItemCommand, RemoveBloatwareCommand, RepairTweakDriftCommand, ControlCenterViewModel, Bloatware, CheckTweakDriftCommand, DetectBloatwareCommand, DisableStartupItemCommand (+17 more)

### Community 14 - "Profile Definitions"
Cohesion: 0.08
Nodes (25): ProfileDefinition, Name, Profile, Purpose, SettingKeys, BuildProject, Configuration, CreatedAt (+17 more)

### Community 15 - "Dashboard View Model"
Cohesion: 0.06
Nodes (34): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+26 more)

### Community 16 - "Windows Source Wizard"
Cohesion: 0.06
Nodes (30): WindowsSourceWizardStep, Architecture, AvailableLanguages, Build, BytesReceived, CanDownload, ChecksumStatus, DestinationDirectory (+22 more)

### Community 17 - "Tweak Definitions"
Cohesion: 0.07
Nodes (29): TweakApplicationTarget, OfflineImage, PostInstall, TweakCategory, Branding, Compatibility, Debloat, Gaming (+21 more)

### Community 18 - "Wizard Steps & Localization"
Cohesion: 0.10
Nodes (13): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, ILocalizationService, LocalizationService, Tagline (+5 more)

### Community 19 - "App Services & ViewModels"
Cohesion: 0.12
Nodes (6): NovaOS.ControlCenter.ViewModels.ControlCenter, NovaOS.ControlCenter.Models, NovaOS.ControlCenter.Views, NovaOS.ControlCenter, NovaOS.ControlCenter.Services, NovaOS.ControlCenter.ViewModels

### Community 20 - "Build Frameworks & Packages"
Cohesion: 0.08
Nodes (29): net10.0, net11.0, net10.0-windows10.0.26100.0, NovaOS.Builder, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Extensions.Http (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231) (+21 more)

### Community 22 - "Navigation Service"
Cohesion: 0.10
Nodes (11): NavigationService, NavigationExtensions, NavigationGuard, NavigationGuardResult, BlockingReason, CanNavigate, NavigationParameters, NavigationRoute (+3 more)

### Community 23 - "Windows Download View Model"
Cohesion: 0.07
Nodes (24): IFidoProvider, IWindowsIsoDownloadService, WindowsDownloadViewModel, AvailableLanguages, BrowseDestinationCommand, BytesReceived, CancelCommand, CanDownload (+16 more)

### Community 24 - "Build Progress Model"
Cohesion: 0.11
Nodes (15): BuildProgress, CurrentStep, IsCompleted, IsRunning, IsSuccess, Message, PercentComplete, StepsCompleted (+7 more)

### Community 25 - "Build Manifest & ISO"
Cohesion: 0.10
Nodes (18): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success (+10 more)

### Community 26 - "Host System Info"
Cohesion: 0.07
Nodes (28): HostSystemInfo, ActivationStatus, Architecture, AvailableRamBytes, BiosManufacturer, BiosVersion, CpuModel, CpuUsagePercent (+20 more)

### Community 27 - "Host System Info"
Cohesion: 0.07
Nodes (28): HostSystemInfo, ActivationStatus, Architecture, AvailableRamBytes, BiosManufacturer, BiosVersion, CpuModel, CpuUsagePercent (+20 more)

### Community 28 - "Host System Info"
Cohesion: 0.07
Nodes (28): HostSystemInfo, ActivationStatus, Architecture, AvailableRamBytes, BiosManufacturer, BiosVersion, CpuModel, CpuUsagePercent (+20 more)

### Community 29 - "Build & Product Models"
Cohesion: 0.13
Nodes (7): NovaOS.Builder.Services, NovaOS.Shared.Contracts, NovaOS.Builder.Models, OutputOptions, OutputDirectory, OutputFileName, WindowsProductProfile

### Community 30 - "Build Pipeline Base"
Cohesion: 0.09
Nodes (12): NovaOS.Builder.Core, BuildPipelineBase, Description, DisplayName, Name, Steps, IBuildPipeline, Description (+4 more)

### Community 31 - "Control Center Config"
Cohesion: 0.09
Nodes (17): ViewModelLocator, BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled, WindowsSourceInfo (+9 more)

### Community 32 - "CI Workflow"
Cohesion: 0.08
Nodes (24): name, runs-on, steps, timeout-minutes, jobs, build-and-test, name, on (+16 more)

### Community 33 - "Windows Source View Model"
Cohesion: 0.09
Nodes (21): WindowsSourceViewModel, Architecture, BrowseCommand, Build, ChecksumStatus, Editions, Get, InspectCommand (+13 more)

### Community 34 - "Theme Resources"
Cohesion: 0.13
Nodes (22): Disabled, VisualState, BorderElement, Determinate, Disabled, FocusBorder, Focused, FocusGlow (+14 more)

### Community 35 - "Windows Source Models"
Cohesion: 0.09
Nodes (20): WindowsImageIndexInfo, Architecture, Description, Edition, Index, Name, SizeBytes, Version (+12 more)

### Community 36 - "Build Wizard Page"
Cohesion: 0.15
Nodes (11): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, Tagline, BackButton, CancelButton (+3 more)

### Community 38 - "Welcome App Services"
Cohesion: 0.16
Nodes (5): NovaOS.Welcome.ViewModels, NovaOS.Welcome.Services, NovaOS.Welcome.Views, NovaOS.Welcome, NovaOS.Welcome.Models

### Community 39 - "Build Pipeline Tests"
Cohesion: 0.23
Nodes (7): BuildPipelineTests, TestBuildStep, Description, DisplayName, Name, Order, TestPipeline

### Community 40 - "Welcome Navigation"
Cohesion: 0.18
Nodes (7): NavigationService, NavigationGuard, NavigationParameters, NavigationRoute, BuildWizard, Dashboard, Settings

### Community 41 - "JSON Serialization Contexts"
Cohesion: 0.11
Nodes (9): BuildProjectJsonContext, NovaConfigurationJsonContext, BuildProjectJsonContext, NovaConfigurationJsonContext, OutputOptions, OutputDirectory, OutputFileName, BuildProjectJsonContext (+1 more)

### Community 42 - "Navigation & Dashboard"
Cohesion: 0.17
Nodes (5): INavigationService, DashboardPage, ViewModel, WizardCompletionPage, WizardCompletionPage

### Community 43 - "Control Center Navigation"
Cohesion: 0.20
Nodes (7): NavigationService, NavigationGuard, NavigationParameters, NavigationRoute, BuildWizard, Dashboard, Settings

### Community 44 - "Build Config & Source Info"
Cohesion: 0.12
Nodes (14): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled, WindowsSourceInfo, Architecture (+6 more)

### Community 45 - "Configuration Service"
Cohesion: 0.15
Nodes (11): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides, ConfigurationService (+3 more)

### Community 46 - "Wizard Step State"
Cohesion: 0.15
Nodes (8): WizardViewModel, CurrentStepInstance, IsBuildIsoActive, IsCompletionActive, IsSystemConfigurationActive, IsWindowsSourceActive, StepOrder, StepTitles

### Community 47 - "FIDO PowerShell Script"
Cohesion: 0.17
Nodes (12): Add-Entry(), Error(), Get-Arch-From-Type(), Get-Code-715-123130-Message(), Get-Translation(), Get-Windows-Download-Links(), Get-Windows-Languages(), Process-Download-Link() (+4 more)

### Community 48 - "Configuration Settings"
Cohesion: 0.11
Nodes (19): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+11 more)

### Community 49 - "Configuration Settings"
Cohesion: 0.11
Nodes (19): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+11 more)

### Community 50 - "Configuration Settings"
Cohesion: 0.11
Nodes (19): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+11 more)

### Community 51 - "Build Context & Steps"
Cohesion: 0.14
Nodes (12): IBuildContext, BuildId, CancellationToken, IsCancellationRequested, SharedData, StartedAt, StepResults, SkippableBuildStep (+4 more)

### Community 52 - "ISO Download Result"
Cohesion: 0.12
Nodes (17): WindowsIsoDownloadResult, BytesDownloaded, Error, FilePath, Status, Success, TotalBytes, WindowsIsoDownloadStatus (+9 more)

### Community 53 - "Builder Theme Resources"
Cohesion: 0.14
Nodes (17): BorderElement, Determinate, FocusBorder, Focused, FocusGlow, Indeterminate, IndeterminateRoot, Normal (+9 more)

### Community 54 - "Builder Configuration"
Cohesion: 0.15
Nodes (11): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides, ConfigurationService (+3 more)

### Community 55 - "Welcome Activity & Status"
Cohesion: 0.14
Nodes (12): ActivityItem, Description, Icon, TimeAgo, ProjectStatus, LastModified, ProjectName, StatusText (+4 more)

### Community 56 - "Configuration Model"
Cohesion: 0.15
Nodes (11): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides, ConfigurationService (+3 more)

### Community 57 - "Control Center Main Page"
Cohesion: 0.17
Nodes (7): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, MainViewModel

### Community 59 - "Nova Profile Selection"
Cohesion: 0.13
Nodes (13): NovaProfile, Everyday, Gaming, GamingAndStreaming, NotSelected, BuildConfigurationViewModel, Get, IsEverydaySelected (+5 more)

### Community 60 - "Nova Profile Selection"
Cohesion: 0.14
Nodes (13): NovaProfile, Everyday, Gaming, GamingAndStreaming, NotSelected, BuildConfigurationViewModel, Get, IsEverydaySelected (+5 more)

### Community 61 - "Nova Profile Selection"
Cohesion: 0.14
Nodes (13): NovaProfile, Everyday, Gaming, GamingAndStreaming, NotSelected, BuildConfigurationViewModel, Get, IsEverydaySelected (+5 more)

### Community 62 - "Welcome Theme Resources"
Cohesion: 0.15
Nodes (16): BorderElement, Determinate, Disabled, FocusBorder, Focused, FocusGlow, IndeterminateRoot, PART_Indicator (+8 more)

### Community 63 - "Control Center Navigation & Dashboard"
Cohesion: 0.16
Nodes (5): INavigationService, Page, DashboardPage, ViewModel, WizardCompletionPage

### Community 64 - "Welcome Main Page"
Cohesion: 0.17
Nodes (8): NavigationView, ContentFrame, NavView, Page, MainPage, ViewModel, Frame, MainViewModel

### Community 65 - "Settings & Checklist"
Cohesion: 0.13
Nodes (14): ChecklistItem, Description, DescriptionKey, Title, TitleKey, SettingsViewModel, Get, ResetConfigurationCommand (+6 more)

### Community 66 - "Welcome Navigation & Dashboard"
Cohesion: 0.16
Nodes (4): INavigationService, Page, DashboardPage, ViewModel

### Community 67 - "Build Step Factory"
Cohesion: 0.18
Nodes (7): BuildStepFactory, IBuildStep, Description, DisplayName, Name, Order, IBuildStepFactory

### Community 68 - "Build Context"
Cohesion: 0.19
Nodes (7): BuildContext, BuildId, CancellationToken, IsCancellationRequested, SharedData, StartedAt, StepResults

### Community 69 - "Windows Download Page"
Cohesion: 0.19
Nodes (5): Page, WindowsDownloadPage, ViewModel, NavigationExtensions, NavigationExtensions

### Community 70 - "System Info Service"
Cohesion: 0.31
Nodes (3): ISystemInfoService, SystemInfoService, MEMORYSTATUSEX

### Community 71 - "Welcome System Info"
Cohesion: 0.20
Nodes (9): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent, ISystemInfoService, SystemInfoService (+1 more)

### Community 72 - "Build Wizard Page"
Cohesion: 0.21
Nodes (6): ILocalizationService, Page, WizardFrame, BuildWizardPage, ViewModel, Frame

### Community 73 - "Windows Source Inspection"
Cohesion: 0.15
Nodes (13): WindowsSourceInspectionResult, Architecture, Build, Error, ImageFilePath, Indexes, Languages, RequiredWorkspaceBytes (+5 more)

### Community 74 - "Wizard Step Base"
Cohesion: 0.15
Nodes (6): WizardStepBase, CanEnter, DisplayTitle, IsValid, StepId, ValidationError

### Community 75 - "Builder Main Page"
Cohesion: 0.23
Nodes (7): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, MainViewModel

### Community 76 - "Control Center Settings"
Cohesion: 0.18
Nodes (8): SettingsViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, LanguageComboBox, Page, SettingsPage, ComboBox

### Community 77 - "Welcome Settings"
Cohesion: 0.18
Nodes (8): SettingsViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, LanguageComboBox, Page, SettingsPage, ComboBox

### Community 78 - "Branding Options"
Cohesion: 0.18
Nodes (10): BrandingOptions, AccentColorHex, ApplyAccentColor, ApplyBootLogo, ApplyLockScreen, ApplyWallpaper, BootLogoPath, BrandName (+2 more)

### Community 79 - "Windows Download Options"
Cohesion: 0.18
Nodes (9): WindowsDownloadOption, Architecture, DisplayName, Edition, Id, Language, Product, Source (+1 more)

### Community 80 - "Download Workflow State"
Cohesion: 0.18
Nodes (9): DownloadWorkflowState, Cancelled, Cancelling, Completed, Downloading, Failed, Idle, Inspecting (+1 more)

### Community 82 - "Pipeline Validation"
Cohesion: 0.27
Nodes (4): PipelineValidationResult, Errors, IsValid, Warnings

### Community 83 - "Completion Wizard Step"
Cohesion: 0.20
Nodes (9): CompletionWizardStep, BuildSummary, DisplayTitle, FileSizeBytes, NextSteps, OutputFileName, OutputPath, OutputSha256 (+1 more)

### Community 84 - "Wizard Step Interface"
Cohesion: 0.22
Nodes (6): IWizardStep, CanEnter, DisplayTitle, IsValid, StepId, ValidationError

### Community 85 - "Builder Project Status"
Cohesion: 0.25
Nodes (6): ProjectStatus, LastModified, ProjectName, StatusText, TargetBuild, Version

### Community 86 - "Builder Settings"
Cohesion: 0.25
Nodes (4): LanguageComboBox, Page, SettingsPage, ComboBox

### Community 87 - "Control Center Project Status"
Cohesion: 0.25
Nodes (6): ProjectStatus, LastModified, ProjectName, StatusText, TargetBuild, Version

### Community 88 - "Welcome Build Config"
Cohesion: 0.25
Nodes (6): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled

### Community 89 - "Welcome Windows Source"
Cohesion: 0.25
Nodes (6): WindowsSourceInfo, Architecture, ChecksumStatus, Edition, IsLoaded, SourcePath

### Community 90 - "System Info P/Invoke"
Cohesion: 0.43
Nodes (3): ISystemInfoService, SystemInfoService, MEMORYSTATUSEX

### Community 91 - "Visual State Groups"
Cohesion: 0.25
Nodes (8): CommonStates, FocusStates, EntranceStates, VisualStateGroup, CommonStates, FocusStates, CommonStates, FocusStates

### Community 92 - "System Config Wizard Step"
Cohesion: 0.25
Nodes (7): SystemConfigurationWizardStep, DisplayTitle, IsEverydaySelected, IsGamingSelected, IsGamingStreamingSelected, SelectedProfile, StepId

### Community 93 - "Build Manifest"
Cohesion: 0.25
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 94 - "Control Center Build ISO"
Cohesion: 0.25
Nodes (6): BuildIsoViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, BuildIsoPage

### Community 95 - "Control Center Windows Source"
Cohesion: 0.25
Nodes (6): WindowsSourceViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, WindowsSourcePage

### Community 96 - "Control Center Build Config"
Cohesion: 0.43
Nodes (3): Page, BuildConfigurationPage, ViewModel

### Community 97 - "Build Manifest"
Cohesion: 0.25
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 98 - "Welcome Build ISO"
Cohesion: 0.25
Nodes (6): BuildIsoViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, BuildIsoPage

### Community 99 - "Welcome Windows Source"
Cohesion: 0.25
Nodes (6): WindowsSourceViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, WindowsSourcePage

### Community 100 - "Windows Download Metadata"
Cohesion: 0.29
Nodes (6): WindowsDownloadInfo, DownloadUrl, ExpiresUtc, FileName, Sha256, SizeBytes

### Community 101 - "Build Project Status"
Cohesion: 0.29
Nodes (7): BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured, ReadyToBuild

### Community 102 - "System Drive Info"
Cohesion: 0.29
Nodes (6): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent

### Community 103 - "Download Progress"
Cohesion: 0.29
Nodes (6): DownloadProgress, BytesReceived, Eta, Percent, SpeedBytesPerSec, TotalBytes

### Community 104 - "Build Configuration Page"
Cohesion: 0.43
Nodes (3): Page, BuildConfigurationPage, ViewModel

### Community 105 - "Build ISO Page"
Cohesion: 0.38
Nodes (3): Page, BuildIsoPage, ViewModel

### Community 106 - "Build Project Status"
Cohesion: 0.29
Nodes (7): BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured, ReadyToBuild

### Community 107 - "System Drive Info"
Cohesion: 0.29
Nodes (6): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent

### Community 108 - "Build Project Status"
Cohesion: 0.29
Nodes (7): BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured, ReadyToBuild

### Community 109 - "Build Configuration Page"
Cohesion: 0.43
Nodes (3): Page, BuildConfigurationPage, ViewModel

### Community 110 - "Build Wizard Steps"
Cohesion: 0.33
Nodes (5): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource

### Community 112 - "Branding Scale Transform"
Cohesion: 0.33
Nodes (6): PressScale, BrandingLeftScale, BrandingRightScale, ScaleTransform, PressScale, PressScale

### Community 113 - "Delayed Build Step"
Cohesion: 0.33
Nodes (5): DelayedBuildStep, Description, DisplayName, Name, Order

### Community 114 - "Failing Build Step"
Cohesion: 0.33
Nodes (5): FailingBuildStep, Description, DisplayName, Name, Order

### Community 115 - "Navigation Guard Result"
Cohesion: 0.33
Nodes (3): NavigationGuardResult, BlockingReason, CanNavigate

### Community 117 - "Navigation Guard Result"
Cohesion: 0.33
Nodes (3): NavigationGuardResult, BlockingReason, CanNavigate

### Community 120 - "Profile Definition"
Cohesion: 0.40
Nodes (5): ProfileDefinition, Name, Profile, Purpose, SettingKeys

### Community 121 - "Checklist Item"
Cohesion: 0.40
Nodes (5): ChecklistItem, Description, DescriptionKey, Title, TitleKey

### Community 122 - "Profile Definition"
Cohesion: 0.40
Nodes (5): ProfileDefinition, Name, Profile, Purpose, SettingKeys

### Community 124 - "Scrollable Content"
Cohesion: 0.50
Nodes (4): ContentElement, ScrollViewer, ContentElement, ContentElement

### Community 125 - "Content Presenter"
Cohesion: 0.50
Nodes (4): ContentPresenter, ContentPresenter, ContentPresenter, ContentPresenter

## Knowledge Gaps
- **912 isolated node(s):** `TrustedHash`, `PinnedVersion`, `PowerShellPath`, `ScriptPath`, `SourceCommit` (+907 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 1042 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **13 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `DashboardViewModel` connect `Dashboard View Model` to `FIDO Integrity Verification`, `Settings & Checklist`, `Dashboard & Branding UI`, `Project Management`, `Activity & Welcome Phases`, `Build Project Model`, `Tests & ViewModels`, `System Info Service`, `Build Wizard Page`, `System Info & Downloads`, `Navigation & Dashboard`, `Build Config & Source Info`, `Configuration Service`, `Builder Project Status`, `Navigation & Project Services`, `Host System Info`?**
  _High betweenness centrality (0.135) - this node is a cross-community bridge._
- **Are the 6 inferred relationships involving `DashboardViewModel` (e.g. with `DeleteProjectCommand` and `Get`) actually correct?**
  _`DashboardViewModel` has 6 INFERRED edges - model-reasoned connections that need verification._
- **What connects `TrustedHash`, `PinnedVersion`, `PowerShellPath` to the rest of the system?**
  _912 weakly-connected nodes found - possible missing edges._
- **Should `FIDO Integrity Verification` be split into smaller, more focused modules?**
  _Cohesion score 0.055622188905547224 - nodes in this community are weakly interconnected._
- **Why does `Page` connect `Dashboard & Branding UI` to `Branding Scale Transform`, `Navigation & Dashboard`, `Visual State Groups`, `Dashboard View Model`?**
  _High betweenness centrality (0.105) - this node is a cross-community bridge._
- **Are the 6 inferred relationships involving `DashboardViewModel` (e.g. with `DeleteProjectCommand` and `Get`) actually correct?**
  _`DashboardViewModel` has 6 INFERRED edges - model-reasoned connections that need verification._
- **Should `Dashboard & Branding UI` be split into smaller, more focused modules?**
  _Cohesion score 0.05028248587570622 - nodes in this community are weakly interconnected._