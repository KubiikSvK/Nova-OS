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
    [ObservableProperty] public partial System.Collections.ObjectModel.ObservableCollection<WindowsImageIndexInfo> Editions { get; set; } = new();
    [ObservableProperty] public partial WindowsImageIndexInfo? SelectedEdition { get; set; }

    partial void OnSelectedEditionChanged(WindowsImageIndexInfo? value)
    {
        var project = _projectService.Current;
        if (project != null && value != null)
        {
            project.Source.Edition = value.Name;
            _ = _projectService.SaveCurrentAsync();
        }
    }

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
            Editions.Clear();
            foreach (var idx in res.Indexes) Editions.Add(idx);
            // Do not silently select index 1; restore from project if available
            var proj = _projectService.Current;
            if (proj != null && !string.IsNullOrEmpty(proj.Source.Edition))
            {
                var restored = Editions.FirstOrDefault(e => e.Name == proj.Source.Edition);
                if (restored != null) SelectedEdition = restored;
            }
            if (SelectedEdition == null && Editions.Count == 1)
            {
                SelectedEdition = Editions[0];
            }
            // Save into current project
            var proj2 = _projectService.Current;
            if (proj2 != null)
            {
                proj2.Source.IsoPath = p;
                proj2.Source.IntegrityVerified = res.Sha256VerifiedAgainstReference;
                proj2.Source.Sha256 = res.Sha256;
                proj2.Source.Architecture = res.Architecture;
                proj2.Source.WindowsVersion = res.Build;
                await _projectService.SaveCurrentAsync();
            }
        }
        finally { IsInspecting = false; }
    }
}
