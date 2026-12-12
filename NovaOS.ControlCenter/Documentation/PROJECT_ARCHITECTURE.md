# Architecture

- Single-project MSIX WinUI 3 app (`NovaOS.Builder.csproj`).
- Entry: `App.xaml.cs` (DI container via ViewModelLocator, language restore from LocalSettings, configuration load), `MainWindow.xaml` (Mica backdrop, title bar), `MainPage.xaml` (NavigationView).
- MVVM via CommunityToolkit.Mvvm source generators (partial properties).
- Services: `INavigationService`, `IProjectDataService`, `IConfigurationService` (in `Services/`).
- ViewModels: `DashboardViewModel`, `MainViewModel`, `BuildConfigurationViewModel`, placeholder view models.
- Models: `ActivityItem`, `BuildConfigInfo`, `ProjectStatus`, `WindowsSourceInfo`, `NovaConfiguration`, `NovaProfile`.
- Configuration model (`NovaConfiguration`): SchemaVersion, SelectedProfile (NovaProfile: NotSelected/Gaming/GamingAndStreaming/Everyday), IsApplied, LastModified.
- Configuration persistence: `ConfigurationService` serializes `NovaConfiguration` to JSON via source-generated `JsonSerializerContext` at `ApplicationData.Current.LocalFolder/nova-config.json`. Load validates SchemaVersion; invalid/missing file falls back to defaults. Reset creates a new default and persists.
- DI: `ViewModelLocator` registers services as singletons (IProjectDataService, INavigationService, IConfigurationService) and ViewModels as transients. `App.OnLaunched` calls `IConfigurationService.Load()` before window activation.
- Profile selection: `BuildConfigurationViewModel.SelectProfile(NovaProfile)` updates `Current.SelectedProfile`, sets `IsApplied=false`, calls `Save()`. Tapped cards on BuildConfigurationPage invoke these handlers.
- Dashboard state: `DashboardViewModel` reads `_configService.Current` and maps SelectedProfile to display string ("Gaming"/"Gaming & Streaming"/"Everyday"/"Not configured"). No fabricated counts or activity entries remain.
- Localization: `Strings/{cs-CZ,en-US,sk-SK}/Resources.resw` consumed via `x:Uid`.
- Theme: `Styles/ThemeResources.xaml` merged in `App.xaml`.
- Fonts: `Assets/Fonts/Exo2Variable.ttf` referenced via ms-appx URI.
- Build: Debug success (0 errors, 0 warnings); Release success with PublishTrimmed=false; trimmed Release blocked by pre-existing MSIX tooling (NETSDK1102).