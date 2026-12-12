# Architecture

- Single-project MSIX WinUI 3 app (`NovaOS.Builder.csproj`).
- Entry: `App.xaml.cs` (DI container, language restore), `MainWindow.xaml` (Mica backdrop, title bar), `MainPage.xaml` (NavigationView).
- MVVM via CommunityToolkit.Mvvm source generators (partial properties).
- Services: `INavigationService`, `IProjectDataService` (in `Services/`).
- ViewModels: `DashboardViewModel`, `MainViewModel`, placeholder view models.
- Models: `ActivityItem`, `BuildConfigInfo`, `ProjectStatus`, `WindowsSourceInfo`.
- Localization: `Strings/{cs-CZ,en-US,sk-SK}/Resources.resw` consumed via `x:Uid`.
- Theme: `Styles/ThemeResources.xaml` merged in `App.xaml`.
- Fonts: `Assets/Fonts/Exo2Variable.ttf` referenced via ms-appx URI.