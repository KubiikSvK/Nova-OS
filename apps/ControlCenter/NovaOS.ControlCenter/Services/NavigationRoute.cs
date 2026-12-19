namespace NovaOS.ControlCenter.Services;

/// <summary>
/// Typed navigation routes for the application shell.
/// Replaces string-tag based navigation with compile-time safety.
/// </summary>
public enum NavigationRoute
{
    /// <summary>Main dashboard — always accessible.</summary>
    Dashboard,

    /// <summary>Build Wizard container (steps 1-4). Entry creates/resumes project.</summary>
    BuildWizard,

    /// <summary>Application settings — always accessible.</summary>
    Settings
}

/// <summary>
/// Navigation parameters for routes that need context.
/// </summary>
public sealed class NavigationParameters
{
    private readonly Dictionary<string, object?> _values = new();

    public void Set<T>(string key, T value) => _values[key] = value;

    public T? Get<T>(string key) => _values.TryGetValue(key, out var v) && v is T t ? t : default;

    public bool Has(string key) => _values.ContainsKey(key);

    /// <summary>Project ID to load when navigating to BuildWizard (resume existing project).</summary>
    public const string ProjectIdKey = "ProjectId";

    /// <summary>Whether this is a fresh wizard start (true) or resume (false).</summary>
    public const string IsNewProjectKey = "IsNewProject";

    /// <summary>Requested wizard step to land on (for deep-linking within wizard).</summary>
    public const string WizardStepKey = "WizardStep";

    /// <summary>Creates NavigationParameters from an object parameter (e.g., from Frame.Navigate).</summary>
    public static NavigationParameters? FromObject(object? parameter)
    {
        return parameter as NavigationParameters;
    }
}

/// <summary>
/// Result of a navigation guard check.
/// </summary>
public sealed class NavigationGuardResult
{
    public bool CanNavigate { get; }
    public string? BlockingReason { get; }

    private NavigationGuardResult(bool canNavigate, string? reason)
    {
        CanNavigate = canNavigate;
        BlockingReason = reason;
    }

    public static NavigationGuardResult Allow() => new(true, null);
    public static NavigationGuardResult Deny(string reason) => new(false, reason);
}

/// <summary>
/// Delegate for navigation guards (pre-navigation validation).
/// </summary>
public delegate NavigationGuardResult NavigationGuard(NavigationRoute route, NavigationParameters? parameters);

/// <summary>
/// Extension methods for easy navigation parameter access in Pages.
/// </summary>
public static class NavigationExtensions
{
    /// <summary>Gets the NavigationParameters passed to this Page via Frame.Navigate.</summary>
    public static NavigationParameters? GetNavigationParameters(this Microsoft.UI.Xaml.Controls.Page page)
    {
        // The parameter is typically available in OnNavigatedTo, but we can also
        // get it from the Frame's content if needed
        return page.GetValue(NavigationParametersProperty) as NavigationParameters;
    }

    /// <summary>Sets the NavigationParameters for this Page (called from OnNavigatedTo).</summary>
    public static void SetNavigationParameters(this Microsoft.UI.Xaml.Controls.Page page, NavigationParameters? parameters)
    {
        page.SetValue(NavigationParametersProperty, parameters);
    }

    private static readonly Microsoft.UI.Xaml.DependencyProperty NavigationParametersProperty =
        Microsoft.UI.Xaml.DependencyProperty.RegisterAttached(
            "NavigationParameters",
            typeof(NavigationParameters),
            typeof(NavigationExtensions),
            new Microsoft.UI.Xaml.PropertyMetadata(null));
}