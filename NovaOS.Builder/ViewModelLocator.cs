using Microsoft.Extensions.DependencyInjection;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels;

namespace NovaOS.Builder;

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
services.AddSingleton<IWindowsImageInspector, WindowsImageInspector>();
services.AddSingleton<ILocalizationService, LocalizationService>();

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

