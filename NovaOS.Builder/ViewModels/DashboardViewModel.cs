using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly IProjectDataService _dataService;
    private readonly IConfigurationService _configService;

    [ObservableProperty]
    public partial ProjectStatus Status { get; set; }

    [ObservableProperty]
    public partial WindowsSourceInfo SourceInfo { get; set; }

    [ObservableProperty]
    public partial BuildConfigInfo BuildConfig { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<ActivityItem> RecentActivity { get; set; }

    public string Tagline => "Your setup. Your experience.";

    public DashboardViewModel(IProjectDataService dataService, IConfigurationService configService)
    {
        _dataService = dataService;
        _configService = configService;
        Status = _dataService.GetStatus();
        SourceInfo = _dataService.GetSourceInfo();
        BuildConfig = _dataService.GetBuildConfig();
        RecentActivity = _dataService.GetRecentActivity();

        // Reflect the persisted profile selection in the dashboard.
        RefreshProfile();
    }

    private void RefreshProfile()
    {
        var cfg = _configService.Current;
        BuildConfig.PresetName = cfg.SelectedProfile switch
        {
            NovaProfile.Gaming => "Gaming",
            NovaProfile.GamingAndStreaming => "Gaming & Streaming",
            NovaProfile.Everyday => "Everyday",
            _ => "Not configured"
        };
    }
}
