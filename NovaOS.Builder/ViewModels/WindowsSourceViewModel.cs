using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using NovaOS.Builder.Services;
using System.IO;
using Windows.Storage.Pickers;

namespace NovaOS.Builder.ViewModels;

public partial class WindowsSourceViewModel : ObservableObject
{
    private readonly IWindowsImageInspector _inspector;
    private readonly IProjectService _projectService;

    [ObservableProperty] public partial string SourcePath { get; set; } = string.Empty;
    [ObservableProperty] public partial string Sha256 { get; set; } = string.Empty;
    [ObservableProperty] public partial string Architecture { get; set; } = "Unknown";
    [ObservableProperty] public partial string Build { get; set; } = "Unknown";
    [ObservableProperty] public partial string ChecksumStatus { get; set; } = "Not verified";
    [ObservableProperty] public partial bool IsInspecting { get; set; }
    [ObservableProperty] public partial string StatusMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial WindowsSourceInspectionResult? LastResult { get; set; }

    public WindowsSourceViewModel(IWindowsImageInspector inspector, IProjectService projectService)
    {
        _inspector = inspector;
        _projectService = projectService;
    }

    [RelayCommand]
    private async Task BrowseAsync()
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".iso");
        picker.FileTypeFilter.Add(".wim");
        picker.FileTypeFilter.Add(".esd");
        var hwnd = App.WindowHandle;
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
        var file = await picker.PickSingleFileAsync();
        if (file == null) return;
        SourcePath = file.Path;
        await InspectAsync(file.Path);
    }

    [RelayCommand]
    private async Task InspectAsync(string? path = null)
    {
        var p = path ?? SourcePath;
        if (string.IsNullOrWhiteSpace(p) || !File.Exists(p)) { StatusMessage = "File not found."; return; }
        IsInspecting = true;
        StatusMessage = "Inspecting...";
        try
        {
            var res = await _inspector.InspectAsync(p);
            LastResult = res;
            Sha256 = res.Sha256;
            Architecture = res.Architecture;
            Build = res.Build;
            ChecksumStatus = res.Sha256VerifiedAgainstReference ? "Verified" : "Calculated (not matched to reference)";
            StatusMessage = res.Success ? $"Found {res.Indexes.Count} image(s)." : (res.Error ?? "Inspection failed.");
            // Save into current project
            var project = _projectService.Current;
            if (project != null)
            {
                project.Source.IsoPath = p;
                project.Source.IntegrityVerified = res.Sha256VerifiedAgainstReference;
                project.Source.Sha256 = res.Sha256;
                await _projectService.SaveCurrentAsync();
            }
        }
        finally { IsInspecting = false; }
    }
}
