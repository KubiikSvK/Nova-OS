using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels.Wizard;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace NovaOS.Builder.ViewModels.Wizard;

/// <summary>
/// Wizard step for selecting system configuration profile.
/// </summary>
public partial class SystemConfigurationWizardStep : WizardStepBase
{
    private readonly IProjectService _projectService;
    private readonly ILocalizationService _loc;

    public override WizardStep StepId => WizardStep.SystemConfiguration;

    public override string DisplayTitle => _loc.GetString("WizardStepSystemConfig.Text");

    [ObservableProperty]
    public partial NovaProfile SelectedProfile { get; set; }

    public bool IsGamingSelected => SelectedProfile == NovaProfile.Gaming;
    public bool IsGamingStreamingSelected => SelectedProfile == NovaProfile.GamingAndStreaming;
    public bool IsEverydaySelected => SelectedProfile == NovaProfile.Everyday;

    public SystemConfigurationWizardStep(IProjectService projectService, ILocalizationService loc)
    {
        _projectService = projectService;
        _loc = loc;
        CanEnter = true;
    }

    public override async Task OnEnterAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        // Initialize from the active project's configuration; default Gaming on first use.
        var cfg = project.Configuration;
        if (cfg.SelectedProfile == NovaProfile.NotSelected)
        {
            cfg.SelectedProfile = NovaProfile.Gaming;
        }
        SelectedProfile = cfg.SelectedProfile;
        await ValidateAsync(project, cancellationToken);
    }

    public override async Task OnExitAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        // Profile changes are persisted immediately via OnSelectedProfileChanged
        await _projectService.SaveCurrentAsync();
    }

    public override async Task<bool> ValidateAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        ValidationError = null;
        IsValid = project.Configuration.SelectedProfile != NovaProfile.NotSelected;
        if (!IsValid)
        {
            ValidationError = _loc.GetString("ValidationNoConfig.Message");
        }
        return IsValid;
    }

    public override void Reset()
    {
        base.Reset();
        SelectedProfile = NovaProfile.NotSelected;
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
        // Re-validate
        _ = ValidateAsync(_projectService.Current!, CancellationToken.None);
    }

    [RelayCommand]
    public void SelectProfile(NovaProfile profile)
    {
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