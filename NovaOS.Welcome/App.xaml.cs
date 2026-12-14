using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace NovaOS.Welcome;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// The main application window. Use <c>App.Window</c> from any class that needs
    /// the window reference (for dialogs, pickers, interop, etc.).
    /// </summary>
    public static Window Window { get; private set; } = null!;

    /// <summary>
    /// The UI thread dispatcher. Use <c>App.DispatcherQueue</c> to marshal calls
    /// to the UI thread. Fully qualified to avoid CS0104 ambiguity with
    /// <see cref="Windows.System.DispatcherQueue"/>.
    /// </summary>
    public static Microsoft.UI.Dispatching.DispatcherQueue DispatcherQueue { get; private set; } = null!;

    /// <summary>
    /// The native window handle (HWND). Use for file pickers,
    /// <c>DataTransferManager</c>, and any WinRT interop that requires
    /// <c>InitializeWithWindow</c>.
    /// </summary>
    public static nint WindowHandle =>
        WinRT.Interop.WindowNative.GetWindowHandle(Window);

    /// <summary>
    /// Initializes the singleton application object.
    /// </summary>
    public App()
    {
        InitializeComponent();
        UnhandledException += (s, e) =>
        {
            try
            {
                var dir = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(dir, "nova-welcome-crash.log"),
                    $"{DateTime.Now:O} {e.Exception}\n");
            }
            catch { }
            e.Handled = true;
        };
    }

    /// <summary>
    /// Invoked when the application is launched.
    /// </summary>
    /// <param name="args">Details about the launch request and process.</param>
    protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        // Restore persisted language preference, or detect from OS on first launch.
        try
        {
            var settings = Windows.Storage.ApplicationData.Current.LocalSettings;
            var saved = settings.Values["AppLanguage"] as string;
            if (!string.IsNullOrWhiteSpace(saved))
            {
                Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = saved;
            }
            else
            {
                var lang = Windows.System.UserProfile.GlobalizationPreferences.Languages.FirstOrDefault() ?? "en-US";
                var culture = lang.ToLowerInvariant().StartsWith("cs") ? "cs-CZ"
                           : lang.ToLowerInvariant().StartsWith("sk") ? "sk-SK"
                           : "en-US";
                Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = culture;
                settings.Values["AppLanguage"] = culture;
            }
        }
        catch
        {
            Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = "en-US";
        }

        // Load persisted configuration early so ViewModels observe the restored state.
        try
        {
            var cfgService = NovaOS.Welcome.ViewModelLocator.GetService<NovaOS.Welcome.Services.IConfigurationService>();
            cfgService.Load();
        }
        catch
        {
            // Swallow: configuration failure must never prevent app launch.
        }

        // One-time run: if already completed, exit immediately
        var welcomeService = NovaOS.Welcome.ViewModelLocator.GetService<NovaOS.Welcome.Services.IWelcomeService>();
        if (!await welcomeService.IsFirstRunAsync())
        {
            // Already completed — exit
            Environment.Exit(0);
            return;
        }

        Window = new MainWindow();
        DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        Window.Activate();
    }
}
