# Graph Report - NOVA-OS  (2026-12-13)

## Corpus Check
- 312 files · ~114,574 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 33 file(s) not represented in the graph (top: .resw 9, (none) 7, .ico 3)

## Summary
- 1846 nodes · 3607 edges · 119 communities (104 shown, 15 thin omitted)
- Extraction: 89% EXTRACTED · 11% INFERRED · 0% AMBIGUOUS · INFERRED: 399 edges (avg confidence: 0.79)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- Community 0
- Community 1
- Community 2
- Community 3
- Community 4
- Community 5
- Community 6
- Community 7
- Community 8
- Community 9
- Community 10
- Community 11
- Community 12
- Community 13
- Community 14
- Community 15
- Community 16
- Community 17
- Community 18
- Community 19
- Community 20
- Community 21
- Community 22
- Community 24
- Community 25
- Community 26
- Community 27
- Community 28
- Community 29
- Community 30
- Community 31
- Community 32
- Community 33
- Community 34
- Community 35
- Community 36
- Community 37
- Community 38
- Community 39
- Community 40
- Community 41
- Community 42
- Community 43
- Community 44
- Community 45
- Community 46
- Community 47
- Community 48
- Community 49
- Community 50
- Community 51
- Community 52
- Community 53
- Community 54
- Community 55
- Community 56
- Community 57
- Community 58
- Community 59
- Community 60
- Community 61
- Community 62
- Community 63
- Community 64
- Community 65
- Community 66
- Community 68
- Community 69
- Community 70
- Community 71
- Community 72
- Community 73
- Community 74
- Community 75
- Community 76
- Community 77
- Community 79
- Community 81
- Community 82
- Community 83
- Community 84
- Community 85
- Community 86
- Community 87
- Community 88
- Community 89
- Community 90
- Community 91
- Community 92
- Community 93
- Community 94
- Community 95
- Community 96
- Community 97
- Community 98
- Community 99
- Community 100
- Community 101
- Community 102
- Community 103
- Community 104
- Community 105
- Community 106
- Community 107
- Community 108
- Community 109
- Community 111
- Community 112
- Community 114
- Community 115

## God Nodes (most connected - your core abstractions)
1. `DashboardViewModel` - 58 edges
2. `DashboardViewModel` - 58 edges
3. `DashboardViewModel` - 58 edges
4. `WindowsDownloadViewModel` - 48 edges
5. `NovaOS.Builder.Services` - 43 edges
6. `HostSystemInfo` - 33 edges
7. `WindowsSourceViewModel` - 33 edges
8. `HostSystemInfo` - 33 edges
9. `HostSystemInfo` - 33 edges
10. `NovaOS.Builder.Models` - 32 edges

## Surprising Connections (you probably didn't know these)
- `BuildProject` --references--> `WindowsSourceSelection`  [EXTRACTED]
  NovaOS.Builder/Models/BuildProject.cs → NovaOS.Shared.Contracts/WindowsSourceModels.cs
- `WindowsSourceInspectionResult` --references--> `WindowsImageIndexInfo`  [EXTRACTED]
  NovaOS.Builder/Services/IWindowsImageInspector.cs → NovaOS.Shared.Contracts/WindowsSourceModels.cs
- `WindowsSourceViewModel` --references--> `WindowsImageIndexInfo`  [EXTRACTED]
  NovaOS.Builder/ViewModels/WindowsSourceViewModel.cs → NovaOS.Shared.Contracts/WindowsSourceModels.cs
- `BuildProject` --references--> `WindowsSourceSelection`  [EXTRACTED]
  NovaOS.ControlCenter/Models/BuildProject.cs → NovaOS.Shared.Contracts/WindowsSourceModels.cs
- `BuildProject` --references--> `WindowsSourceSelection`  [EXTRACTED]
  NovaOS.Welcome/Models/BuildProject.cs → NovaOS.Shared.Contracts/WindowsSourceModels.cs

## Import Cycles
- None detected.

## Communities (119 total, 15 thin omitted)

### Community 0 - "Community 0"
Cohesion: 0.05
Nodes (43): DefaultFidoIntegrityVerifier, TrustedHash, DefaultFidoProcessRunner, FidoOptions, PinnedVersion, PowerShellPath, ScriptPath, SourceCommit (+35 more)

### Community 1 - "Community 1"
Cohesion: 0.05
Nodes (34): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides, DownloadProgress (+26 more)

### Community 2 - "Community 2"
Cohesion: 0.06
Nodes (28): ActivityItem, Description, Icon, TimeAgo, BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName (+20 more)

### Community 3 - "Community 3"
Cohesion: 0.05
Nodes (35): WindowsLanguageOption, DownloadWorkflowState, Cancelled, Cancelling, Completed, Downloading, Failed, Idle (+27 more)

### Community 4 - "Community 4"
Cohesion: 0.07
Nodes (27): NovaProfile, Everyday, Gaming, GamingAndStreaming, NotSelected, ProfileDefinition, Name, Profile (+19 more)

### Community 5 - "Community 5"
Cohesion: 0.06
Nodes (33): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+25 more)

### Community 6 - "Community 6"
Cohesion: 0.06
Nodes (33): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+25 more)

### Community 7 - "Community 7"
Cohesion: 0.08
Nodes (24): BuildProject, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt, Name (+16 more)

### Community 8 - "Community 8"
Cohesion: 0.06
Nodes (33): DashboardViewModel, BeforeYouInstall, BiosDisplay, BuildConfig, BuildEngineReadiness, ConfigReadiness, CpuDisplay, CpuUsageDisplay (+25 more)

### Community 9 - "Community 9"
Cohesion: 0.07
Nodes (29): TweakApplicationTarget, OfflineImage, PostInstall, TweakCategory, Branding, Compatibility, Debloat, Gaming (+21 more)

### Community 10 - "Community 10"
Cohesion: 0.10
Nodes (10): BoolToVisibilityConverter, InverseBoolConverter, SelectedCardBackgroundConverter, SelectedCardBorderBrushConverter, BoolToVisibilityConverter, SelectedCardBackgroundConverter, SelectedCardBorderBrushConverter, BoolToVisibilityConverter (+2 more)

### Community 11 - "Community 11"
Cohesion: 0.09
Nodes (18): WindowsProductProfile, BuildProject, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt (+10 more)

### Community 12 - "Community 12"
Cohesion: 0.07
Nodes (28): net10.0-windows10.0.26100.0, NovaOS.Builder, CommunityToolkit.Mvvm (8.4.2), Microsoft.Extensions.DependencyInjection (11.0.1), Microsoft.Extensions.Http (11.0.1), Microsoft.Windows.SDK.BuildTools (10.0.28000.3231), Microsoft.Windows.SDK.BuildTools.WinApp (0.8.0), Microsoft.WindowsAppSDK (2.7.2) (+20 more)

### Community 14 - "Community 14"
Cohesion: 0.07
Nodes (28): HostSystemInfo, ActivationStatus, Architecture, AvailableRamBytes, BiosManufacturer, BiosVersion, CpuModel, CpuUsagePercent (+20 more)

### Community 15 - "Community 15"
Cohesion: 0.07
Nodes (28): HostSystemInfo, ActivationStatus, Architecture, AvailableRamBytes, BiosManufacturer, BiosVersion, CpuModel, CpuUsagePercent (+20 more)

### Community 16 - "Community 16"
Cohesion: 0.07
Nodes (28): HostSystemInfo, ActivationStatus, Architecture, AvailableRamBytes, BiosManufacturer, BiosVersion, CpuModel, CpuUsagePercent (+20 more)

### Community 17 - "Community 17"
Cohesion: 0.10
Nodes (17): BuildProject, Configuration, CreatedAt, CurrentStep, History, Id, ModifiedAt, Name (+9 more)

### Community 18 - "Community 18"
Cohesion: 0.18
Nodes (4): NovaOS.Builder.Views, NovaOS.Builder.ViewModels, NovaOS.ControlCenter.Views, NovaOS.Builder

### Community 19 - "Community 19"
Cohesion: 0.13
Nodes (10): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, ILocalizationService, LocalizationService, Tagline (+2 more)

### Community 20 - "Community 20"
Cohesion: 0.08
Nodes (24): name, runs-on, steps, timeout-minutes, jobs, build-and-test, name, on (+16 more)

### Community 21 - "Community 21"
Cohesion: 0.17
Nodes (8): INavigationService, NavigationService, NavigationGuard, NavigationParameters, NavigationRoute, BuildWizard, Dashboard, Settings

### Community 22 - "Community 22"
Cohesion: 0.14
Nodes (8): NovaOS.Welcome.ViewModels, NovaOS.Welcome.Services, NovaOS.Welcome.Views, NovaOS.Welcome, NovaOS.Welcome.Models, ViewModelLocator, ViewModelLocator, BuildIsoPage

### Community 24 - "Community 24"
Cohesion: 0.10
Nodes (20): WindowsSourceViewModel, Architecture, BrowseCommand, Build, ChecksumStatus, Editions, Get, InspectCommand (+12 more)

### Community 25 - "Community 25"
Cohesion: 0.16
Nodes (9): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, ILocalizationService, LocalizationService, Tagline (+1 more)

### Community 26 - "Community 26"
Cohesion: 0.19
Nodes (7): NavigationService, NavigationGuard, NavigationParameters, NavigationRoute, BuildWizard, Dashboard, Settings

### Community 27 - "Community 27"
Cohesion: 0.10
Nodes (20): WindowsImageIndexInfo, Architecture, Description, Edition, Index, Name, SizeBytes, Version (+12 more)

### Community 28 - "Community 28"
Cohesion: 0.15
Nodes (7): NovaOS.Shared.Contracts, BuildProjectJsonContext, NovaConfigurationJsonContext, BuildProjectJsonContext, NovaConfigurationJsonContext, BuildProjectJsonContext, NovaConfigurationJsonContext

### Community 29 - "Community 29"
Cohesion: 0.18
Nodes (5): NovaOS.ControlCenter.Models, NovaOS.ControlCenter, NovaOS.ControlCenter.Services, NovaOS.ControlCenter.ViewModels, ViewModelLocator

### Community 30 - "Community 30"
Cohesion: 0.17
Nodes (6): WizardStep, BuildIso, Completion, SystemConfiguration, WindowsSource, BuildWizardPage

### Community 31 - "Community 31"
Cohesion: 0.17
Nodes (12): Add-Entry(), Error(), Get-Arch-From-Type(), Get-Code-715-123130-Message(), Get-Translation(), Get-Windows-Download-Links(), Get-Windows-Languages(), Process-Download-Link() (+4 more)

### Community 32 - "Community 32"
Cohesion: 0.11
Nodes (19): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+11 more)

### Community 33 - "Community 33"
Cohesion: 0.12
Nodes (17): WindowsIsoDownloadResult, BytesDownloaded, Error, FilePath, Status, Success, TotalBytes, WindowsIsoDownloadStatus (+9 more)

### Community 34 - "Community 34"
Cohesion: 0.19
Nodes (3): NovaOS.ControlCenter.Converters, NovaOS.Welcome.Converters, NovaOS.Builder.Converters

### Community 35 - "Community 35"
Cohesion: 0.20
Nodes (5): INavigationService, Page, DashboardPage, ViewModel, WizardCompletionPage

### Community 36 - "Community 36"
Cohesion: 0.15
Nodes (15): BackButton, CancelButton, NextButton, Page, Step01Label, Step02Label, Step03Label, Step04Label (+7 more)

### Community 37 - "Community 37"
Cohesion: 0.16
Nodes (15): BackButton, CancelButton, NextButton, Page, Step01Label, Step02Label, Step03Label, Step04Label (+7 more)

### Community 38 - "Community 38"
Cohesion: 0.15
Nodes (14): BackButton, CancelButton, Page, Step01Label, Step02Label, Step03Label, Step04Label, StepProgress (+6 more)

### Community 39 - "Community 39"
Cohesion: 0.21
Nodes (6): NavigationService, NavigationGuard, NavigationRoute, BuildWizard, Dashboard, Settings

### Community 40 - "Community 40"
Cohesion: 0.17
Nodes (5): INavigationService, IProjectService, Current, Projects, WizardCompletionPage

### Community 41 - "Community 41"
Cohesion: 0.20
Nodes (4): NavigationExtensions, NavigationParameters, NavigationExtensions, NavigationExtensions

### Community 42 - "Community 42"
Cohesion: 0.15
Nodes (13): WindowsIsoDownloadProgress, BytesReceived, Eta, Percent, SpeedBytesPerSec, State, TotalBytes, WindowsIsoDownloadState (+5 more)

### Community 43 - "Community 43"
Cohesion: 0.19
Nodes (4): ILocalizationService, LocalizationService, Tagline, SourceTypeDisplay

### Community 44 - "Community 44"
Cohesion: 0.15
Nodes (13): WindowsSourceInspectionResult, Architecture, Build, Error, ImageFilePath, Indexes, Languages, RequiredWorkspaceBytes (+5 more)

### Community 45 - "Community 45"
Cohesion: 0.21
Nodes (8): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, NavigationView, MainViewModel

### Community 46 - "Community 46"
Cohesion: 0.21
Nodes (8): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled, IProjectDataService, ProjectDataService

### Community 47 - "Community 47"
Cohesion: 0.17
Nodes (8): SettingsViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, LanguageComboBox, Page, SettingsPage, ComboBox

### Community 48 - "Community 48"
Cohesion: 0.21
Nodes (8): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, NavigationView, MainViewModel

### Community 49 - "Community 49"
Cohesion: 0.18
Nodes (10): NovaProfile, Everyday, Gaming, GamingAndStreaming, NotSelected, ProfileDefinition, Name, Profile (+2 more)

### Community 50 - "Community 50"
Cohesion: 0.17
Nodes (12): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+4 more)

### Community 51 - "Community 51"
Cohesion: 0.21
Nodes (8): ContentFrame, NavView, Page, MainPage, ViewModel, Frame, NavigationView, MainViewModel

### Community 52 - "Community 52"
Cohesion: 0.18
Nodes (10): NovaProfile, Everyday, Gaming, GamingAndStreaming, NotSelected, ProfileDefinition, Name, Profile (+2 more)

### Community 53 - "Community 53"
Cohesion: 0.17
Nodes (12): ConfigurationSetting, Category, CurrentValue, DefaultValue, Description, DetailedExplanation, IsReversible, Key (+4 more)

### Community 54 - "Community 54"
Cohesion: 0.21
Nodes (4): IProjectService, Current, Projects, WizardCompletionPage

### Community 55 - "Community 55"
Cohesion: 0.18
Nodes (8): SettingsViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, LanguageComboBox, Page, SettingsPage, ComboBox

### Community 56 - "Community 56"
Cohesion: 0.24
Nodes (4): ConfigurationService, Current, IConfigurationService, Current

### Community 57 - "Community 57"
Cohesion: 0.20
Nodes (8): BuildConfigurationViewModel, Get, IsEverydaySelected, IsGamingSelected, IsGamingStreamingSelected, ResetConfigurationCommand, SelectedProfile, SelectProfileCommand

### Community 58 - "Community 58"
Cohesion: 0.25
Nodes (6): ActivityItem, Description, Icon, TimeAgo, IProjectDataService, ProjectDataService

### Community 59 - "Community 59"
Cohesion: 0.24
Nodes (4): ConfigurationService, Current, IConfigurationService, Current

### Community 60 - "Community 60"
Cohesion: 0.20
Nodes (8): BuildConfigurationViewModel, Get, IsEverydaySelected, IsGamingSelected, IsGamingStreamingSelected, ResetConfigurationCommand, SelectedProfile, SelectProfileCommand

### Community 62 - "Community 62"
Cohesion: 0.20
Nodes (9): ChecklistItem, Description, DescriptionKey, Title, TitleKey, SettingsViewModel, Get, ResetConfigurationCommand (+1 more)

### Community 63 - "Community 63"
Cohesion: 0.33
Nodes (9): EditionArchText, IntegrityText, OutputText, Page, ProfileText, ProjectNameText, ReadinessText, SourceText (+1 more)

### Community 64 - "Community 64"
Cohesion: 0.33
Nodes (9): EditionArchText, IntegrityText, OutputText, Page, ProfileText, ProjectNameText, ReadinessText, SourceText (+1 more)

### Community 65 - "Community 65"
Cohesion: 0.22
Nodes (6): AppTitleBar, RootFrame, Window, MainWindow, Frame, TitleBar

### Community 66 - "Community 66"
Cohesion: 0.33
Nodes (9): EditionArchText, IntegrityText, OutputText, Page, ProfileText, ProjectNameText, ReadinessText, SourceText (+1 more)

### Community 68 - "Community 68"
Cohesion: 0.25
Nodes (6): ProjectStatus, LastModified, ProjectName, StatusText, TargetBuild, Version

### Community 69 - "Community 69"
Cohesion: 0.25
Nodes (6): WindowsSourceInfo, Architecture, ChecksumStatus, Edition, IsLoaded, SourcePath

### Community 70 - "Community 70"
Cohesion: 0.25
Nodes (6): BuildConfigInfo, ComponentsSelected, ModernAppsOptimized, PresetName, TelemetryStripped, TweaksEnabled

### Community 71 - "Community 71"
Cohesion: 0.25
Nodes (6): ProjectStatus, LastModified, ProjectName, StatusText, TargetBuild, Version

### Community 72 - "Community 72"
Cohesion: 0.25
Nodes (6): WindowsSourceInfo, Architecture, ChecksumStatus, Edition, IsLoaded, SourcePath

### Community 73 - "Community 73"
Cohesion: 0.22
Nodes (6): WindowsSourceViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, WindowsSourcePage

### Community 74 - "Community 74"
Cohesion: 0.25
Nodes (5): Application, App, DispatcherQueue, Window, WindowHandle

### Community 75 - "Community 75"
Cohesion: 0.25
Nodes (5): Application, App, DispatcherQueue, Window, WindowHandle

### Community 76 - "Community 76"
Cohesion: 0.43
Nodes (3): ISystemInfoService, SystemInfoService, MEMORYSTATUSEX

### Community 79 - "Community 79"
Cohesion: 0.25
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 81 - "Community 81"
Cohesion: 0.25
Nodes (7): net10.0, Microsoft.Extensions.Http (11.0.1), Microsoft.NET.Sdk, Microsoft.NET.Test.Sdk (17.11.1), Moq (4.20.72), MSTest.TestAdapter (3.6.1), MSTest.TestFramework (3.6.1)

### Community 82 - "Community 82"
Cohesion: 0.29
Nodes (4): LanguageComboBox, Page, SettingsPage, ComboBox

### Community 83 - "Community 83"
Cohesion: 0.25
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 84 - "Community 84"
Cohesion: 0.25
Nodes (6): BuildIsoViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, BuildIsoPage

### Community 85 - "Community 85"
Cohesion: 0.25
Nodes (6): WindowsSourceViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page, WindowsSourcePage

### Community 86 - "Community 86"
Cohesion: 0.25
Nodes (8): BuildManifest, BuildDate, BuildId, ConfigurationSummary, FileSizeBytes, OutputPath, Sha256, Success

### Community 87 - "Community 87"
Cohesion: 0.29
Nodes (6): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent

### Community 88 - "Community 88"
Cohesion: 0.52
Nodes (3): ISystemInfoService, SystemInfoService, MEMORYSTATUSEX

### Community 89 - "Community 89"
Cohesion: 0.38
Nodes (3): Page, BuildIsoPage, ViewModel

### Community 90 - "Community 90"
Cohesion: 0.29
Nodes (7): BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured, ReadyToBuild

### Community 91 - "Community 91"
Cohesion: 0.29
Nodes (7): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides

### Community 92 - "Community 92"
Cohesion: 0.29
Nodes (7): SettingState, Applied, Configured, Default, Failed, PendingApplication, RequiresRestart

### Community 93 - "Community 93"
Cohesion: 0.29
Nodes (6): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent

### Community 94 - "Community 94"
Cohesion: 0.29
Nodes (3): NavigationGuardResult, BlockingReason, CanNavigate

### Community 95 - "Community 95"
Cohesion: 0.29
Nodes (5): Application, App, DispatcherQueue, Window, WindowHandle

### Community 96 - "Community 96"
Cohesion: 0.29
Nodes (7): BuildProjectStatus, BuildCompleted, BuildFailed, BuildInProgress, Configured, NotConfigured, ReadyToBuild

### Community 97 - "Community 97"
Cohesion: 0.29
Nodes (7): NovaConfiguration, HasCustomOverrides, IsApplied, LastModified, SchemaVersion, SelectedProfile, SettingOverrides

### Community 98 - "Community 98"
Cohesion: 0.29
Nodes (7): SettingState, Applied, Configured, Default, Failed, PendingApplication, RequiresRestart

### Community 99 - "Community 99"
Cohesion: 0.29
Nodes (6): DriveInfoModel, FreeBytes, Model, Name, TotalBytes, UsagePercent

### Community 100 - "Community 100"
Cohesion: 0.52
Nodes (3): ISystemInfoService, SystemInfoService, MEMORYSTATUSEX

### Community 101 - "Community 101"
Cohesion: 0.33
Nodes (3): Page, DashboardPage, ViewModel

### Community 102 - "Community 102"
Cohesion: 0.33
Nodes (5): AppTitleBar, RootFrame, Window, Frame, TitleBar

### Community 103 - "Community 103"
Cohesion: 0.33
Nodes (3): NavigationGuardResult, BlockingReason, CanNavigate

### Community 104 - "Community 104"
Cohesion: 0.33
Nodes (5): AppTitleBar, RootFrame, Window, Frame, TitleBar

### Community 105 - "Community 105"
Cohesion: 0.40
Nodes (3): Page, DashboardPage, ViewModel

### Community 106 - "Community 106"
Cohesion: 0.33
Nodes (3): NavigationGuardResult, BlockingReason, CanNavigate

### Community 107 - "Community 107"
Cohesion: 0.33
Nodes (5): BuildIsoViewModel, Get, ResetConfigurationCommand, SelectProfileCommand, Page

### Community 108 - "Community 108"
Cohesion: 0.40
Nodes (5): ChecklistItem, Description, DescriptionKey, Title, TitleKey

### Community 109 - "Community 109"
Cohesion: 0.40
Nodes (5): ChecklistItem, Description, DescriptionKey, Title, TitleKey

### Community 111 - "Community 111"
Cohesion: 0.67
Nodes (3): OutputOptions, OutputDirectory, OutputFileName

## Knowledge Gaps
- **755 isolated node(s):** `net10.0`, `Microsoft.NET.Test.Sdk (17.11.1)`, `MSTest.TestAdapter (3.6.1)`, `MSTest.TestFramework (3.6.1)`, `Microsoft.Extensions.Http (11.0.1)` (+750 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 872 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **15 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `DashboardViewModel` connect `Community 6` to `Community 2`, `Community 100`, `Community 101`, `Community 70`, `Community 71`, `Community 72`, `Community 109`, `Community 16`, `Community 17`, `Community 19`, `Community 23`, `Community 22`, `Community 54`, `Community 58`, `Community 59`, `Community 62`?**
  _High betweenness centrality (0.091) - this node is a cross-community bridge._
- **Are the 6 inferred relationships involving `DashboardViewModel` (e.g. with `DeleteProjectCommand` and `Get`) actually correct?**
  _`DashboardViewModel` has 6 INFERRED edges - model-reasoned connections that need verification._
- **What connects `net10.0`, `Microsoft.NET.Test.Sdk (17.11.1)`, `MSTest.TestAdapter (3.6.1)` to the rest of the system?**
  _755 weakly-connected nodes found - possible missing edges._
- **Should `Community 0` be split into smaller, more focused modules?**
  _Cohesion score 0.05291970802919708 - nodes in this community are weakly interconnected._
- **Why does `DashboardViewModel` connect `Community 5` to `Community 2`, `Community 68`, `Community 69`, `Community 40`, `Community 105`, `Community 11`, `Community 76`, `Community 108`, `Community 46`, `Community 15`, `Community 23`, `Community 56`, `Community 25`, `Community 29`, `Community 62`?**
  _High betweenness centrality (0.082) - this node is a cross-community bridge._
- **Are the 6 inferred relationships involving `DashboardViewModel` (e.g. with `DeleteProjectCommand` and `Get`) actually correct?**
  _`DashboardViewModel` has 6 INFERRED edges - model-reasoned connections that need verification._
- **Should `Community 1` be split into smaller, more focused modules?**
  _Cohesion score 0.05224963715529753 - nodes in this community are weakly interconnected._