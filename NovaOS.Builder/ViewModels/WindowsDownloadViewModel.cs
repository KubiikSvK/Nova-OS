using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.ViewModels;

public partial class WindowsDownloadViewModel : ObservableObject
{
    private readonly IWindowsDownloadProvider _provider;
    private readonly IWindowsImageInspector _inspector;
    private readonly IProjectService _projectService;

    [ObservableProperty] public partial System.Collections.ObjectModel.ObservableCollection<WindowsDownloadOption> Releases { get; set; } = new();
    [ObservableProperty] public partial WindowsDownloadOption? SelectedRelease { get; set; }
    [ObservableProperty] public partial string DestinationPath { get; set; } = string.Empty;
    [ObservableProperty] public partial double ProgressPercent { get; set; }
    [ObservableProperty] public partial string StatusMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsDownloading { get; set; }
    [ObservableProperty] public partial string SpeedText { get; set; } = string.Empty;
    [ObservableProperty] public partial string EtaText { get; set; } = string.Empty;

    private CancellationTokenSource? _cts;

    public WindowsDownloadViewModel(IWindowsDownloadProvider provider, IWindowsImageInspector inspector, IProjectService projectService)
    {
        _provider = provider;
        _inspector = inspector;
        _projectService = projectService;
    }

    [RelayCommand]
    private async Task LoadReleasesAsync()
    {
        StatusMessage = "Loading releases...";
        var list = await _provider.GetAvailableReleasesAsync();
        Releases.Clear();
        foreach (var r in list) Releases.Add(r);
        StatusMessage = $"{Releases.Count} release(s) available from Microsoft.";
    }

    [RelayCommand]
    private async Task DownloadAsync()
    {
        if (SelectedRelease == null) { StatusMessage = "Select a release."; return; }
        if (string.IsNullOrWhiteSpace(DestinationPath)) { StatusMessage = "Choose destination path."; return; }
        IsDownloading = true;
        _cts = new CancellationTokenSource();
        try
        {
            var info = await _provider.ResolveDownloadAsync(SelectedRelease, _cts.Token);
            var progress = new Progress<DownloadProgress>(p =>
            {
                ProgressPercent = p.Percent;
                SpeedText = $"{p.SpeedBytesPerSec / 1024 / 1024:0.00} MB/s";
                EtaText = p.Eta == TimeSpan.Zero ? "" : $"ETA {p.Eta:mm\\:ss}";
            });
            var path = await _provider.DownloadAsync(info, DestinationPath, progress, _cts.Token);
            StatusMessage = "Download complete. Inspecting...";
            var res = await _inspector.InspectAsync(path, _cts.Token);
            var proj = _projectService.Current;
            if (proj != null)
            {
                proj.Source.IsoPath = path;
                proj.Source.Architecture = res.Architecture;
                proj.Source.WindowsVersion = res.Build;
                proj.Source.Sha256 = res.Sha256;
                proj.Source.Language = SelectedRelease.Language;
                await _projectService.SaveCurrentAsync();
            }
            StatusMessage = res.Success ? $"ISO saved and inspected: {path}" : (res.Error ?? "Inspection failed.");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally { IsDownloading = false; _cts = null; }
    }

    [RelayCommand]
    private void Cancel() => _cts?.Cancel();
}