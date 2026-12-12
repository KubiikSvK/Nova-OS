using CommunityToolkit.Mvvm.ComponentModel;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.ViewModels;

public partial class WindowsSourceViewModel : ObservableObject
{
}

public partial class BuildConfigurationViewModel : ObservableObject
{
    private readonly IConfigurationService _configService;

    public BuildConfigurationViewModel(IConfigurationService configService)
    {
        _configService = configService;
    }

    public NovaConfiguration Configuration => _configService.Current;

    public void SelectProfile(NovaProfile profile)
    {
        _configService.Current.SelectedProfile = profile;
        _configService.Current.IsApplied = false;
        _configService.Save();
    }

    public void ResetConfiguration() => _configService.Reset();
}

public partial class BuildIsoViewModel : ObservableObject
{
}

public partial class SettingsViewModel : ObservableObject
{
}