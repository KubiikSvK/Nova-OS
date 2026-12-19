using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.ViewModels;


public partial class BuildConfigurationViewModel : ObservableObject
{
    private readonly IProjectService _projectService;

    [ObservableProperty]
    public partial NovaProfile SelectedProfile { get; set; }

    public bool IsGamingSelected => SelectedProfile == NovaProfile.Gaming;
    public bool IsGamingStreamingSelected => SelectedProfile == NovaProfile.GamingAndStreaming;
    public bool IsEverydaySelected => SelectedProfile == NovaProfile.Everyday;

    public BuildConfigurationViewModel(IProjectService projectService)
    {
        _projectService = projectService;
        // Initialize from the active project's configuration; default Gaming on first use.
        var cfg = _projectService.Current.Configuration;
        if (cfg.SelectedProfile == NovaProfile.NotSelected)
        {
            cfg.SelectedProfile = NovaProfile.Gaming;
        }
        SelectedProfile = cfg.SelectedProfile;

        _projectService.CurrentChanged += (_, _) =>
        {
            var c = _projectService.Current.Configuration;
            if (c.SelectedProfile == NovaProfile.NotSelected)
                c.SelectedProfile = NovaProfile.Gaming;
            SelectedProfile = c.SelectedProfile;
        };
    }

    partial void OnSelectedProfileChanged(NovaProfile value)
    {
        var cfg = _projectService.Current.Configuration;
        if (cfg.SelectedProfile != value)
        {
            cfg.SelectedProfile = value;
            cfg.IsApplied = false;
            cfg.LastModified = DateTime.UtcNow;
            _ = _projectService.SaveCurrentAsync();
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
        _projectService.Current.Configuration = new NovaConfiguration { SelectedProfile = NovaProfile.Gaming };
        SelectedProfile = NovaProfile.Gaming;
        _ = _projectService.SaveCurrentAsync();
    }
}

public partial class BuildIsoViewModel : ObservableObject
{
}

public partial class SettingsViewModel : ObservableObject
{
}

