using Microsoft.Extensions.DependencyInjection;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels;
using NovaOS.Builder.ViewModels.Wizard;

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
        services.AddSingleton<IFidoProcessRunner, DefaultFidoProcessRunner>();
        services.AddSingleton<IFidoIntegrityVerifier, DefaultFidoIntegrityVerifier>();
        services.AddSingleton<IFidoProvider>(sp =>
        {
            var opts = new FidoOptions
            {
                ScriptPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Tools", "Fido.ps1"),
            };
            return new FidoProvider(opts, sp.GetRequiredService<IFidoProcessRunner>(), sp.GetRequiredService<IFidoIntegrityVerifier>());
        });
        services.AddHttpClient("WindowsIsoDownload", client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
        });
        services.AddSingleton<WindowsIsoDownloadOptions>();
        services.AddSingleton<IWindowsIsoDownloadService, WindowsIsoDownloadService>();

        // ViewModels
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<WindowsSourceViewModel>();
        services.AddTransient<BuildConfigurationViewModel>();
        services.AddTransient<BuildIsoViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<MainViewModel>();
        services.AddTransient<WindowsDownloadViewModel>();

        // Wizard State Machine
        services.AddTransient<WizardViewModel>();
        services.AddTransient<WindowsSourceWizardStep>();
        services.AddTransient<SystemConfigurationWizardStep>();
        services.AddTransient<BuildIsoWizardStep>();
        services.AddTransient<CompletionWizardStep>();

        _serviceProvider = services.BuildServiceProvider();
    }

    public static T GetService<T>() where T : notnull => _serviceProvider.GetRequiredService<T>();
}

