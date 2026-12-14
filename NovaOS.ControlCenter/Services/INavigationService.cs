using Microsoft.UI.Xaml.Controls;

namespace NovaOS.ControlCenter.Services;

public interface INavigationService
{
    void SetFrame(Frame frame);

    /// <summary>Navigate to a typed route with optional parameters.</summary>
    bool Navigate(NavigationRoute route, NavigationParameters? parameters = null);

    /// <summary>Navigate to a typed route with a guard. Guard runs before navigation; if it denies, navigation is cancelled.</summary>
    bool Navigate(NavigationRoute route, NavigationParameters? parameters, NavigationGuard guard);

    void GoBack();

    /// <summary>Register a guard for a specific route. Multiple guards can be chained; all must allow.</summary>
    void RegisterGuard(NavigationRoute route, NavigationGuard guard);
}

public class NavigationService : INavigationService
{
    private Frame? _frame;
    private readonly Dictionary<NavigationRoute, Type> _routeMap = new();
    private readonly Dictionary<NavigationRoute, List<NavigationGuard>> _guards = new();

    public NavigationService()
    {
        // Route-to-page type mapping
        _routeMap[NavigationRoute.Dashboard] = typeof(Views.ControlCenterPage);
        _routeMap[NavigationRoute.BuildWizard] = typeof(Views.BuildWizardPage);
        _routeMap[NavigationRoute.Settings] = typeof(Views.SettingsPage);
    }

    public void SetFrame(Frame frame)
    {
        _frame = frame;
    }

    public bool Navigate(NavigationRoute route, NavigationParameters? parameters = null)
    {
        return Navigate(route, parameters, null);
    }

    public bool Navigate(NavigationRoute route, NavigationParameters? parameters, NavigationGuard? guard)
    {
        if (_frame == null) return false;

        // Run registered guards for this route
        if (_guards.TryGetValue(route, out var routeGuards))
        {
            foreach (var routeGuard in routeGuards)
            {
                var result = routeGuard(route, parameters);
                if (!result.CanNavigate)
                {
                    System.Diagnostics.Debug.WriteLine($"Navigation guard denied {route}: {result.BlockingReason}");
                    return false;
                }
            }
        }

        // Run ad-hoc guard if provided
        if (guard != null)
        {
            var result = guard(route, parameters);
            if (!result.CanNavigate)
            {
                System.Diagnostics.Debug.WriteLine($"Ad-hoc guard denied {route}: {result.BlockingReason}");
                return false;
            }
        }

        if (!_routeMap.TryGetValue(route, out var pageType))
        {
            System.Diagnostics.Debug.WriteLine($"No page type registered for route {route}");
            return false;
        }

        return _frame.Navigate(pageType, parameters);
    }

    public void GoBack()
    {
        if (_frame != null && _frame.CanGoBack)
        {
            _frame.GoBack();
        }
    }

    public void RegisterGuard(NavigationRoute route, NavigationGuard guard)
    {
        if (!_guards.ContainsKey(route))
        {
            _guards[route] = new List<NavigationGuard>();
        }
        _guards[route].Add(guard);
    }
}