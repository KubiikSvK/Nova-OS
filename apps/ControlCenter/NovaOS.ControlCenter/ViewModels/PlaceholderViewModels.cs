using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NovaOS.ControlCenter.Models;
using NovaOS.ControlCenter.Services;

namespace NovaOS.ControlCenter.ViewModels;

public partial class WindowsSourceViewModel : ObservableObject
{
}

public partial class BuildConfigurationViewModel : ObservableObject
{
    private readonly IConfigurationService _configService;

    [ObservableProperty]
    public partial NovaProfile SelectedProfile { get; set; }

    public bool IsGamingSelected => SelectedProfile == NovaProfile.Gaming;
    public bool IsGamingStreamingSelected => SelectedProfile == NovaProfile.GamingAndStreaming;
    public bool IsEverydaySelected => SelectedProfile == NovaProfile.Everyday;

    public BuildConfigurationViewModel(IConfigurationService configService)
    {
        _configService = configService;
        // Initialize from persisted state; default Gaming on first launch.
        var cfg = _configService.Current;
        if (cfg.SelectedProfile == NovaProfile.NotSelected)
        {
            cfg.SelectedProfile = NovaProfile.Gaming;
            _configService.Save();
        }
        SelectedProfile = cfg.SelectedProfile;
    }

    partial void OnSelectedProfileChanged(NovaProfile value)
    {
        var cfg = _configService.Current;
        if (cfg.SelectedProfile != value)
        {
            cfg.SelectedProfile = value;
            cfg.IsApplied = false;
            cfg.LastModified = DateTime.UtcNow;
            _configService.Save();
        }
        OnPropertyChanged(nameof(IsGamingSelected));
        OnPropertyChanged(nameof(IsGamingStreamingSelected));
        OnPropertyChanged(nameof(IsEverydaySelected));
    }

    [RelayCommand]
    public void SelectProfile(NovaProfile profile)
    {
        // Avoid unnecessary writes when re-selecting the same profile.
        if (SelectedProfile == profile) return;
        SelectedProfile = profile;
    }

    [RelayCommand]
    public void ResetConfiguration()
    {
        _configService.Reset();
        SelectedProfile = NovaProfile.Gaming;
    }
}

public partial class BuildIsoViewModel : ObservableObject
{
}

public partial class SettingsViewModel : ObservableObject
{
}
