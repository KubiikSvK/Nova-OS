using Microsoft.Extensions.DependencyInjection;
using NovaOS.ControlCenter.Services;
using NovaOS.ControlCenter.ViewModels;

namespace NovaOS.ControlCenter;

public static class ViewModelLocator
{
    private static readonly IServiceProvider _serviceProvider;

    static ViewModelLocator()
    {
        var services = new ServiceCollection();

        // Services
        services.AddSingleton<IProjectDataService, ProjectDataService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IConfigurationService, ConfigurationService>();
        services.AddSingleton<IProjectService, ProjectService>();
services.AddSingleton<ISystemInfoService, SystemInfoService>();
services.AddSingleton<ILocalizationService, LocalizationService>();
services.AddSingleton<ISystemMonitorService, SystemMonitorService>();
services.AddTransient<ControlCenterViewModel>();

        // ViewModels
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<WindowsSourceViewModel>();
        services.AddTransient<BuildConfigurationViewModel>();
        services.AddTransient<BuildIsoViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<MainViewModel>();

        _serviceProvider = services.BuildServiceProvider();
    }

    public static T GetService<T>() where T : notnull => _serviceProvider.GetRequiredService<T>();
}
