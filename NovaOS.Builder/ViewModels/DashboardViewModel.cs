using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.ViewModels;

public class ChecklistItem : ObservableObject
{
    public string TitleKey { get; set; } = string.Empty;
    public string DescriptionKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public partial class DashboardViewModel : ObservableObject
{
    private readonly IProjectService _projectService;
    private readonly IConfigurationService _configService;
    private readonly ISystemInfoService _systemInfoService;
    private readonly ILocalizationService _loc;

    [ObservableProperty]
    public partial HostSystemInfo HostSystem { get; set; } = new();

    // Formatted display properties for hardware info
    public string CpuDisplay => (HostSystem?.PhysicalCores ?? 0) > 0
        ? $"{HostSystem!.PhysicalCores} cores / {HostSystem.LogicalProcessors} threads"
        : $"{HostSystem?.LogicalProcessors ?? 0} threads";

    public string CpuUsageDisplay => HostSystem?.CpuUsagePercent >= 0
        ? $"{HostSystem.CpuUsagePercent:F1}%"
        : "Unavailable";

    public string RamTotalDisplay => HostSystem?.TotalRamBytes > 0
        ? $"{HostSystem.TotalRamBytes / 1024.0 / 1024.0 / 1024.0:F1} GB"
        : "Unavailable";

    public string RamUsedDisplay => HostSystem?.UsedRamBytes > 0
        ? $"{HostSystem.UsedRamBytes / 1024.0 / 1024.0 / 1024.0:F1} GB"
        : "Unavailable";

    public string RamAvailableDisplay => HostSystem?.AvailableRamBytes > 0
        ? $"{HostSystem.AvailableRamBytes / 1024.0 / 1024.0 / 1024.0:F1} GB"
        : "Unavailable";

    public string GpuDisplay => HostSystem?.GpuModels?.Count > 0 && HostSystem.GpuModels[0] != "Unavailable" && HostSystem.GpuModels[0] != "Unknown"
        ? HostSystem.GpuModels[0]
        : "Unavailable";

    public string GpuVramDisplay
    {
        get
        {
            if (HostSystem?.GpuVramBytes?.Count > 0 && HostSystem.GpuVramBytes[0] > 0)
                return $"{HostSystem.GpuVramBytes[0] / 1024.0 / 1024.0 / 1024.0:F1} GB";
            return "Unavailable";
        }
    }

    public string BiosDisplay => !string.IsNullOrWhiteSpace(HostSystem?.BiosManufacturer) && HostSystem.BiosManufacturer != "Unavailable" && HostSystem.BiosManufacturer != "Unknown"
        ? $"{HostSystem.BiosManufacturer} {HostSystem.BiosVersion}"
        : "Unavailable";

    public string SecureBootDisplay => HostSystem?.SecureBootEnabled == true ? "Enabled" : "Disabled";

    public string TpmDisplay => HostSystem?.TpmPresent == true
        ? $"Present (v{HostSystem.TpmVersion})"
        : "Not present";

    public string DefenderDisplay => HostSystem?.DefenderStatus ?? "Unavailable";

    public string FirewallDisplay => HostSystem?.FirewallStatus ?? "Unavailable";

    public string MotherboardDisplay => !string.IsNullOrWhiteSpace(HostSystem?.MotherboardManufacturer) && HostSystem.MotherboardManufacturer != "Unavailable" && HostSystem.MotherboardManufacturer != "Unknown"
        ? $"{HostSystem.MotherboardManufacturer} {HostSystem.MotherboardModel}"
        : "Unavailable";

    public string FirmwareDisplay => HostSystem?.FirmwareMode ?? "Unavailable";

    [ObservableProperty]
    public partial ProjectStatus Status { get; set; } = new();

    [ObservableProperty]
    public partial WindowsSourceInfo SourceInfo { get; set; } = new();

    [ObservableProperty]
    public partial BuildConfigInfo BuildConfig { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<BuildProject> Projects { get; set; } = new();

    [ObservableProperty]
    public partial BuildProject? CurrentProject { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<ChecklistItem> BeforeYouInstall { get; set; } = new();

    [ObservableProperty]
    public partial string HostReadiness { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TargetReadiness { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SourceReadiness { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ConfigReadiness { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StorageReadiness { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string BuildEngineReadiness { get; set; } = string.Empty;

    public string Tagline => _loc.GetString("DashboardTaglineValue");

    public DashboardViewModel(IProjectService projectService, IConfigurationService configService, ISystemInfoService systemInfoService, ILocalizationService loc)
    {
        _projectService = projectService;
        _configService = configService;
        _systemInfoService = systemInfoService;
        _loc = loc;
        _projectService.CurrentChanged += (_, _) => Refresh();

        // Initialize async - fire and forget for initial load
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await RefreshSystemInfoAsync().ConfigureAwait(false);
        Refresh();
        InitChecklist();
    }

    private async Task RefreshSystemInfoAsync()
    {
        HostSystem = await _systemInfoService.GetHostSystemInfoAsync().ConfigureAwait(false);
        OnPropertyChanged(nameof(CpuDisplay));
        OnPropertyChanged(nameof(CpuUsageDisplay));
        OnPropertyChanged(nameof(RamTotalDisplay));
        OnPropertyChanged(nameof(RamUsedDisplay));
        OnPropertyChanged(nameof(RamAvailableDisplay));
        OnPropertyChanged(nameof(GpuDisplay));
        OnPropertyChanged(nameof(GpuVramDisplay));
        OnPropertyChanged(nameof(BiosDisplay));
        OnPropertyChanged(nameof(SecureBootDisplay));
        OnPropertyChanged(nameof(TpmDisplay));
        OnPropertyChanged(nameof(DefenderDisplay));
        OnPropertyChanged(nameof(FirewallDisplay));
        OnPropertyChanged(nameof(MotherboardDisplay));
        OnPropertyChanged(nameof(FirmwareDisplay));
    }

    private void InitChecklist()
    {
        BeforeYouInstall = new ObservableCollection<ChecklistItem>
        {
            new() { Title = _loc.GetString("ChecklistBackupData.Title"), Description = _loc.GetString("ChecklistBackupData.Description") },
            new() { Title = _loc.GetString("ChecklistNetworkDrivers.Title"), Description = _loc.GetString("ChecklistNetworkDrivers.Description") },
            new() { Title = _loc.GetString("ChecklistHardwareCompat.Title"), Description = _loc.GetString("ChecklistHardwareCompat.Description") },
            new() { Title = _loc.GetString("ChecklistInstallUsb.Title"), Description = _loc.GetString("ChecklistInstallUsb.Description") },
            new() { Title = _loc.GetString("ChecklistWindowsLicense.Title"), Description = _loc.GetString("ChecklistWindowsLicense.Description") },
            new() { Title = _loc.GetString("ChecklistPowerConnected.Title"), Description = _loc.GetString("ChecklistPowerConnected.Description") },
            new() { Title = _loc.GetString("ChecklistAccountAccess.Title"), Description = _loc.GetString("ChecklistAccountAccess.Description") }
        };
    }

    private void Refresh()
    {
        var project = _projectService.Current;
        Status = new ProjectStatus
        {
            ProjectName = project?.Name ?? _loc.GetString("DefaultProjectName"),
            StatusText = project?.Status.ToString() ?? _loc.GetString("StatusNotConfigured"),
            LastModified = project?.ModifiedAt ?? DateTime.Now
        };
        SourceInfo = new WindowsSourceInfo
        {
            SourcePath = project?.Source?.IsoPath ?? string.Empty,
            ChecksumStatus = project?.Source?.ChecksumCalculated == true ? _loc.GetString("StatusCalculated") : _loc.GetString("StatusNotCalculated")
        };
        BuildConfig = new BuildConfigInfo
        {
            PresetName = _configService.Current.SelectedProfile switch
            {
                NovaProfile.Gaming => _loc.GetString("ProfileGaming"),
                NovaProfile.GamingAndStreaming => _loc.GetString("ProfileGamingStreaming"),
                NovaProfile.Everyday => _loc.GetString("ProfileEveryday"),
                _ => _loc.GetString("StatusNotConfigured")
            }
        };
        Projects = new ObservableCollection<BuildProject>(_projectService.Projects);
        CurrentProject = project;

        HostReadiness = _loc.GetString("StatusReady");
        TargetReadiness = _loc.GetString("StatusNotChecked");
        SourceReadiness = string.IsNullOrEmpty(project?.Source?.IsoPath) ? _loc.GetString("StatusNotChecked") : _loc.GetString("StatusReady");
        ConfigReadiness = project?.Status == BuildProjectStatus.Configured ? _loc.GetString("StatusReady") : _loc.GetString("StatusNotChecked");
        StorageReadiness = HostSystem.Drives.Any(d => d.FreeBytes > 0) ? _loc.GetString("StatusReady") : _loc.GetString("StatusWarning");
        BuildEngineReadiness = _loc.GetString("StatusUnavailable");
    }

    [RelayCommand]
    private void StartNewProject()
    {
        _projectService.CreateProject();
        Refresh();
    }

    [RelayCommand]
    private async Task OpenProjectAsync(Guid id)
    {
        await _projectService.LoadProjectAsync(id);
        Refresh();
    }

    [RelayCommand]
    private async Task DeleteProjectAsync(Guid id)
    {
        await _projectService.DeleteProjectAsync(id);
        Refresh();
    }

    [RelayCommand]
    private async Task RefreshSystemAsync()
    {
        await _systemInfoService.RefreshCacheAsync().ConfigureAwait(false);
        await RefreshSystemInfoAsync().ConfigureAwait(false);
    }
}