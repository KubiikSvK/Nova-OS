using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using NovaOS.Builder.Services;
using NovaOS.Builder.Models;
using NovaOS.Shared.Contracts;
using System.IO;
using Windows.Storage.Pickers;

namespace NovaOS.Builder.ViewModels;

public partial class WindowsSourceViewModel : ObservableObject
{
    private readonly IWindowsImageInspector _inspector;
    private readonly IProjectService _projectService;

    [ObservableProperty] public partial string SourcePath { get; set; } = string.Empty;
    [ObservableProperty] public partial string SourceType { get; set; } = "Local";
    [ObservableProperty] public partial string ValidationStatus { get; set; } = "Not inspected";
    [ObservableProperty] public partial string Sha256 { get; set; } = string.Empty;
    [ObservableProperty] public partial string Architecture { get; set; } = "Unknown";
    [ObservableProperty] public partial string Build { get; set; } = "Unknown";
    [ObservableProperty] public partial string ChecksumStatus { get; set; } = "Calculated";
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
            project.Source.SelectedImageIndex = value.Index;
            _ = _projectService.SaveCurrentAsync();
        }
    }

    public WindowsSourceViewModel(IWindowsImageInspector inspector, IProjectService projectService)
    {
        _inspector = inspector;
        _projectService = projectService;
        RestoreFromProject();
    }

    private void RestoreFromProject()
    {
        var proj = _projectService.Current;
        if (proj == null) return;
        var src = proj.Source ?? new WindowsSourceSelection();
        if (string.IsNullOrWhiteSpace(src.IsoPath)) return;
        if (!File.Exists(src.IsoPath)) return;
        SourcePath = src.IsoPath;
        SourceType = string.IsNullOrWhiteSpace(src.SourceType) ? "Local" : src.SourceType;
        Sha256 = src.Sha256;
        Architecture = string.IsNullOrWhiteSpace(src.Architecture) ? "Unknown" : src.Architecture;
        Build = string.IsNullOrWhiteSpace(src.WindowsVersion) ? "Unknown" : src.WindowsVersion;
        ValidationStatus = string.IsNullOrWhiteSpace(src.ImageInspectionStatus) ? "Not inspected" : src.ImageInspectionStatus;
        ChecksumStatus = src.ChecksumCalculated ? "Calculated" : "Calculated";
        StatusMessage = "Restored from project.";
        Editions.Clear();
        var indexes = src.ImageIndexes ?? new List<WindowsImageIndexInfo>();
        foreach (var idx in indexes) Editions.Add(idx);
        if (indexes.Count > 0)
        {
            WindowsImageIndexInfo? restored = null;
            if (src.SelectedImageIndex >= 0)
                restored = Editions.FirstOrDefault(e => e.Index == src.SelectedImageIndex);
            if (restored == null && !string.IsNullOrEmpty(src.Edition))
                restored = Editions.FirstOrDefault(e => e.Name == src.Edition);
            if (restored != null) SelectedEdition = restored;
            else if (Editions.Count == 1) SelectedEdition = Editions[0];
        }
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
        SourceType = "Local";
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
            ChecksumStatus = "Calculated";
            StatusMessage = res.Success ? $"Found {res.Indexes.Count} image(s)." : (res.Error ?? "Inspection failed.");
            Editions.Clear();
            if (!res.Success)
            {
                SelectedEdition = null;
                ValidationStatus = "Invalid";
            }
            else
            {
                foreach (var idx in res.Indexes) Editions.Add(idx);
                ValidationStatus = "Valid";
            }
            var proj = _projectService.Current;
            if (proj != null)
            {
                WindowsImageIndexInfo? restored = null;
                if (proj.Source.SelectedImageIndex >= 0)
                    restored = Editions.FirstOrDefault(e => e.Index == proj.Source.SelectedImageIndex);
                if (restored == null && !string.IsNullOrEmpty(proj.Source.Edition))
                    restored = Editions.FirstOrDefault(e => e.Name == proj.Source.Edition);
                if (restored != null) SelectedEdition = restored;
            }
            if (SelectedEdition == null && Editions.Count == 1)
            {
                SelectedEdition = Editions[0];
            }
            var proj2 = _projectService.Current;
            if (proj2 != null && res.Success)
            {
                proj2.Source.IsoPath = p;
                proj2.Source.SourceType = SourceType;
                proj2.Source.ChecksumCalculated = true;
                proj2.Source.Sha256 = res.Sha256;
                proj2.Source.Architecture = res.Architecture;
                proj2.Source.WindowsVersion = res.Build;
                proj2.Source.ImageIndexes = res.Indexes.ToList();
                proj2.Source.ImageInspectionStatus = "Valid";
                await _projectService.SaveCurrentAsync();
            }
            else if (proj2 != null)
            {
                proj2.Source.IsoPath = string.Empty;
                proj2.Source.Sha256 = string.Empty;
                proj2.Source.ChecksumCalculated = false;
                proj2.Source.ImageIndexes.Clear();
                proj2.Source.ImageInspectionStatus = "Invalid";
                await _projectService.SaveCurrentAsync();
            }
        }
        finally { IsInspecting = false; }
    }
}