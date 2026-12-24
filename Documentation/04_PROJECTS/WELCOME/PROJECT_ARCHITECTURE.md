# Architecture

- Single-project MSIX WinUI 3 app (`NovaOS.Welcome.csproj`).
- Entry: `App.xaml.cs` (DI container via ViewModelLocator, language restore from LocalSettings, configuration load), `MainWindow.xaml` (Mica backdrop, title bar), `MainPage.xaml` (NavigationView).
- MVVM via CommunityToolkit.Mvvm source generators (partial properties).
- Services (all registered as singletons in `ViewModelLocator`): `INavigationService`, `IProjectDataService`, `IConfigurationService`, `IProjectService`, `ISystemInfoService`, `ILocalizationService`.
- ViewModels (transients): `MainViewModel`, `DashboardViewModel`, `BuildConfigurationViewModel` (implemented); `WindowsSourceViewModel`, `BuildIsoViewModel`, `SettingsViewModel` (empty placeholders in `PlaceholderViewModels.cs`).
- Models: `ActivityItem`, `BuildConfigInfo`, `ProjectStatus`, `WindowsSourceInfo`, `NovaConfiguration` (+ `NovaProfile` enum), `BuildProject` (+ `BuildProjectStatus`, `WizardStep`, `OutputOptions`, `BuildManifest`), `HostSystemInfo`/`DriveInfoModel` (SystemInfo), `WindowsSourceSelection` (from `NovaOS.Shared.Contracts`). Note: Welcome does not use `WindowsImageIndexInfo` directly.
- JSON contexts: `NovaConfigurationJsonContext` (NovaConfiguration), `BuildProjectJsonContext` (BuildProject, WindowsSourceSelection, OutputOptions, BuildManifest). Note: Welcome does not register WindowsImageIndexInfo or List<WindowsImageIndexInfo> (shared contract gap).
- Configuration model (`NovaConfiguration`): SchemaVersion, SelectedProfile (NovaProfile: NotSelected/Gaming/GamingAndStreaming/Everyday), IsApplied, LastModified.
- Configuration persistence: `ConfigurationService` serializes `NovaConfiguration` to JSON via source-generated `JsonSerializerContext` at `ApplicationData.Current.LocalFolder/nova-config.json`. Load validates SchemaVersion; invalid/missing file falls back to defaults. Reset creates a new default and persists.
- Project persistence: `ProjectService` stores projects as JSON in `LocalFolder/Projects/{id}.json` plus `index.json` (CRUD: CreateProject, LoadProjectAsync, SetCurrent). `IProjectDataService` (ProjectDataService) returns static empty defaults (placeholder).
- System info: `SystemInfoService.GetHostSystemInfo()` reads registry (ProductName, DisplayVersion, CurrentBuild), SoftwareProtectionPlatform for activation, MEMORYSTATUSEX via kernel32, plus CPU/GPU/motherboard/BIOS/TPM/Defender/Firewall/drives.
- Navigation: `NavigationRoute` enum (Dashboard, BuildWizard, Settings); route map registers only these 3 routes. NavView items: Dashboard, Start Configuration (wizard tag). Settings via IsSettingsVisible. WindowsSource/BuildConfiguration/BuildIso/WizardCompletion pages exist as Views but are not in the route map (used via wizard flow/direct navigation).
- Profile selection: `BuildConfigurationViewModel.SelectProfile(NovaProfile)` updates `Current.SelectedProfile`, sets `IsApplied=false`, calls `Save()`. Tapped cards on BuildConfigurationPage invoke these handlers.
- Dashboard state: `DashboardViewModel` reads `_configService.Current` and maps SelectedProfile to display string ("Gaming"/"Gaming & Streaming"/"Everyday"/"Not configured"). No fabricated counts or activity entries remain.
- Localization: `Strings/{cs-CZ,en-US,sk-SK}/Resources.resw` consumed via `x:Uid`.
- Theme: `Styles/ThemeResources.xaml` merged in `App.xaml`.
- Fonts: `Assets/Fonts/Exo2Variable.ttf` referenced via ms-appx URI.
- Build: Debug success (0 errors, 0 warnings); Release success with PublishTrimmed=false; trimmed Release blocked by pre-existing MSIX tooling (NETSDK1102).