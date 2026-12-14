using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels.Wizard;
using NovaOS.Shared.Contracts;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage.Pickers;

namespace NovaOS.Builder.ViewModels.Wizard;

/// <summary>
/// Wizard step for selecting Windows source (local ISO or download).
/// </summary>
public partial class WindowsSourceWizardStep : WizardStepBase
{
    private readonly IWindowsImageInspector _inspector;
    private readonly IProjectService _projectService;
    private readonly ILocalizationService _loc;
    private readonly IFidoProvider _fido;
    private readonly IWindowsIsoDownloadService _downloader;
    private CancellationTokenSource? _downloadCts;

    public override WizardStep StepId => WizardStep.WindowsSource;

    public override string DisplayTitle => _loc.GetString("WizardStepWindowsSource.Text");

    [ObservableProperty] public partial string SourcePath { get; set; } = string.Empty;
    [ObservableProperty] public partial string SourceType { get; set; } = "Local";
    [ObservableProperty] public partial string ValidationStatus { get; set; } = string.Empty;
    [ObservableProperty] public partial string Sha256 { get; set; } = string.Empty;
    [ObservableProperty] public partial string Architecture { get; set; } = string.Empty;
    [ObservableProperty] public partial string Build { get; set; } = string.Empty;
    [ObservableProperty] public partial string ChecksumStatus { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsInspecting { get; set; }
    [ObservableProperty] public partial string StatusMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial WindowsSourceInspectionResult? LastResult { get; set; }
    [ObservableProperty] public partial System.Collections.ObjectModel.ObservableCollection<WindowsImageIndexInfo> Editions { get; set; } = new();
    [ObservableProperty] public partial WindowsImageIndexInfo? SelectedEdition { get; set; }

    // Download-related properties
    [ObservableProperty] public partial System.Collections.ObjectModel.ObservableCollection<WindowsDownloadOption> Releases { get; set; } = new();
    [ObservableProperty] public partial WindowsDownloadOption? SelectedRelease { get; set; }
    [ObservableProperty] public partial System.Collections.ObjectModel.ObservableCollection<WindowsLanguageOption> AvailableLanguages { get; set; } = new(WindowsLanguageOption.Supported);
    [ObservableProperty] public partial WindowsLanguageOption? SelectedLanguage { get; set; }
    [ObservableProperty] public partial string DestinationDirectory { get; set; } = string.Empty;
    [ObservableProperty] public partial string DestinationFileName { get; set; } = "NovaOS.iso";
    [ObservableProperty] public partial DownloadWorkflowState DownloadState { get; set; } = DownloadWorkflowState.Idle;
    [ObservableProperty] public partial double DownloadProgress { get; set; }
    [ObservableProperty] public partial long BytesReceived { get; set; }
    [ObservableProperty] public partial long? TotalBytes { get; set; }
    [ObservableProperty] public partial string SpeedText { get; set; } = string.Empty;
    [ObservableProperty] public partial string EtaText { get; set; } = string.Empty;
    [ObservableProperty] public partial string? DownloadError { get; set; }

    public bool IsDownloadBusy => DownloadState is DownloadWorkflowState.Resolving or DownloadWorkflowState.Downloading or DownloadWorkflowState.Cancelling or DownloadWorkflowState.Inspecting;
    public bool CanDownload => !IsDownloadBusy && SelectedRelease != null && !string.IsNullOrWhiteSpace(DestinationDirectory);

    public WindowsSourceWizardStep(
        IWindowsImageInspector inspector,
        IProjectService projectService,
        ILocalizationService loc,
        IFidoProvider fido,
        IWindowsIsoDownloadService downloader)
    {
        _inspector = inspector;
        _projectService = projectService;
        _loc = loc;
        _fido = fido;
        _downloader = downloader;

        ValidationStatus = _loc.GetString("ValueNotInspected.Text");
        Architecture = _loc.GetString("ValueUnknown.Text");
        Build = _loc.GetString("ValueUnknown.Text");
        ChecksumStatus = _loc.GetString("ValueNotCalculated.Text");
        SelectedLanguage = WindowsLanguageOption.Supported.First();

        CanEnter = true;
    }

    public override async Task OnEnterAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        RestoreFromProject(project);
        if (Releases.Count == 0)
        {
            await LoadReleasesAsync(cancellationToken);
        }
        await ValidateAsync(project, cancellationToken);
    }

    public override async Task OnExitAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        // Persist source selection to project
        if (!string.IsNullOrWhiteSpace(SourcePath))
        {
            project.Source.IsoPath = SourcePath;
            project.Source.SourceType = SourceType;
        }
        await _projectService.SaveCurrentAsync();
    }

    public override async Task<bool> ValidateAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        ValidationError = null;

        var hasValidSource = !string.IsNullOrWhiteSpace(project.Source.IsoPath) &&
                            File.Exists(project.Source.IsoPath) &&
                            project.Source.ChecksumCalculated &&
                            !string.IsNullOrWhiteSpace(project.Source.Sha256) &&
                            project.Source.ImageIndexes?.Count > 0;

        IsValid = hasValidSource;

        if (!hasValidSource)
        {
            ValidationError = _loc.GetString("ValidationNoSource.Message");
        }

        return IsValid;
    }

    public override void Reset()
    {
        base.Reset();
        SourcePath = string.Empty;
        SourceType = "Local";
        ValidationStatus = _loc.GetString("ValueNotInspected.Text");
        Sha256 = string.Empty;
        Architecture = _loc.GetString("ValueUnknown.Text");
        Build = _loc.GetString("ValueUnknown.Text");
        ChecksumStatus = _loc.GetString("ValueNotCalculated.Text");
        StatusMessage = string.Empty;
        LastResult = null;
        Editions.Clear();
        SelectedEdition = null;
        DownloadState = DownloadWorkflowState.Idle;
        DownloadProgress = 0;
        DownloadError = null;
    }

    private void RestoreFromProject(BuildProject project)
    {
        var src = project.Source;
        if (string.IsNullOrWhiteSpace(src.IsoPath) || !File.Exists(src.IsoPath)) return;

        SourcePath = src.IsoPath;
        SourceType = string.IsNullOrWhiteSpace(src.SourceType) ? "Local" : src.SourceType;
        Sha256 = src.Sha256;
        Architecture = string.IsNullOrWhiteSpace(src.Architecture) ? _loc.GetString("ValueUnknown.Text") : src.Architecture;
        Build = string.IsNullOrWhiteSpace(src.WindowsVersion) ? _loc.GetString("ValueUnknown.Text") : src.WindowsVersion;
        ValidationStatus = src.ImageInspectionStatus switch
        {
            "Valid" => _loc.GetString("ValueValid.Text"),
            "Invalid" => _loc.GetString("ValueInvalid.Text"),
            _ => _loc.GetString("ValueNotInspected.Text"),
        };
        ChecksumStatus = src.ChecksumCalculated ? _loc.GetString("ValueCalculated.Text") : _loc.GetString("ValueNotCalculated.Text");
        StatusMessage = _loc.GetString("StatusRestoredFromProject.Text");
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

    partial void OnDownloadStateChanged(DownloadWorkflowState value)
    {
        OnPropertyChanged(nameof(IsDownloadBusy));
        OnPropertyChanged(nameof(CanDownload));
    }

    partial void OnSelectedReleaseChanged(WindowsDownloadOption? value) => OnPropertyChanged(nameof(CanDownload));
    partial void OnDestinationDirectoryChanged(string value) => OnPropertyChanged(nameof(CanDownload));

    partial void OnSelectedLanguageChanged(WindowsLanguageOption? value)
    {
        var project = _projectService.Current;
        if (project != null && value != null)
        {
            project.Source.Language = value.Locale;
            _ = _projectService.SaveCurrentAsync();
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
            Architecture = string.IsNullOrWhiteSpace(res.Architecture) ? _loc.GetString("ValueUnknown.Text") : res.Architecture;
            Build = string.IsNullOrWhiteSpace(res.Build) ? _loc.GetString("ValueUnknown.Text") : res.Build;
            ChecksumStatus = _loc.GetString("ValueCalculated.Text");
            StatusMessage = res.Success ? string.Format(_loc.GetString("StatusFoundImages.Text"), res.Indexes.Count) : (res.Error ?? _loc.GetString("StatusInspectionFailed.Text"));
            Editions.Clear();
            if (!res.Success)
            {
                SelectedEdition = null;
                ValidationStatus = _loc.GetString("ValueInvalid.Text");
            }
            else
            {
                foreach (var idx in res.Indexes) Editions.Add(idx);
                ValidationStatus = _loc.GetString("ValueValid.Text");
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

    [RelayCommand]
    private async Task LoadReleasesAsync(CancellationToken cancellationToken = default)
    {
        StatusMessage = _loc.GetString("WindowsDownloadLoadingReleases");
        var list = await Task.Run(() => WindowsProductProfile.Supported.Select(p => new WindowsDownloadOption
        {
            Id = p.Id,
            Product = p.Product,
            Version = p.Version,
            Architecture = p.Architecture,
            Language = WindowsLanguageOption.Supported.FirstOrDefault()?.FidoLanguage ?? "English",
            DisplayName = p.DisplayName,
            Source = "Microsoft",
        }).ToList(), cancellationToken);
        Releases.Clear();
        foreach (var r in list) Releases.Add(r);
        StatusMessage = string.Format(_loc.GetString("WindowsDownloadReleasesLoaded"), Releases.Count);
    }

    [RelayCommand]
    private async Task BrowseDestinationAsync()
    {
        var picker = new FolderPicker();
        picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
        picker.FileTypeFilter.Add("*");
        var hwnd = App.WindowHandle;
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
        var folder = await picker.PickSingleFolderAsync();
        if (folder == null) return;
        DestinationDirectory = folder.Path;
    }

    [RelayCommand]
    private async Task DownloadAsync()
    {
        if (SelectedRelease == null) { StatusMessage = _loc.GetString("WindowsDownloadSelectRelease"); return; }
        if (string.IsNullOrWhiteSpace(DestinationDirectory)) { StatusMessage = _loc.GetString("WindowsDownloadChooseDestination"); return; }
        if (IsDownloadBusy) return;

        DownloadError = null;
        DownloadProgress = 0;
        BytesReceived = 0;
        TotalBytes = null;
        SpeedText = string.Empty;
        EtaText = string.Empty;
        _downloadCts = new CancellationTokenSource();

        try
        {
            DownloadState = DownloadWorkflowState.Resolving;
            StatusMessage = _loc.GetString("WindowsDownloadResolving");
            var fidoResult = await _fido.ResolveUrlAsync(
                SelectedRelease.Product,
                string.IsNullOrWhiteSpace(SelectedRelease.Edition) ? "Pro" : SelectedRelease.Edition,
                SelectedLanguage?.FidoLanguage ?? SelectedRelease.Language,
                SelectedRelease.Architecture,
                _downloadCts.Token);

            if (_downloadCts.IsCancellationRequested) { DownloadState = DownloadWorkflowState.Cancelled; StatusMessage = _loc.GetString("WindowsDownloadCancelled"); return; }

            if (!fidoResult.Success || string.IsNullOrWhiteSpace(fidoResult.Url))
            {
                DownloadState = DownloadWorkflowState.Failed;
                DownloadError = fidoResult.Error ?? _loc.GetString("WindowsDownloadResolveFailed");
                StatusMessage = string.Empty;
                return;
            }

            DownloadState = DownloadWorkflowState.Downloading;
            StatusMessage = _loc.GetString("WindowsDownloadDownloading");
            var progress = new Progress<WindowsIsoDownloadProgress>(p =>
            {
                BytesReceived = p.BytesReceived;
                TotalBytes = p.TotalBytes;
                DownloadProgress = p.Percent ?? 0;
                SpeedText = p.SpeedBytesPerSec > 0 ? $"{p.SpeedBytesPerSec / 1024 / 1024:0.00} MB/s" : string.Empty;
                EtaText = p.Eta.HasValue && p.Eta.Value > TimeSpan.Zero ? $"ETA {p.Eta.Value:mm\\:ss}" : string.Empty;
            });

            var result = await _downloader.DownloadAsync(fidoResult.Url, DestinationDirectory, DestinationFileName, progress, _downloadCts.Token);

            if (result.Status == WindowsIsoDownloadStatus.Cancelled)
            {
                DownloadState = DownloadWorkflowState.Cancelled;
                StatusMessage = _loc.GetString("WindowsDownloadCancelled");
                return;
            }

            if (!result.Success || string.IsNullOrWhiteSpace(result.FilePath))
            {
                DownloadState = DownloadWorkflowState.Failed;
                DownloadError = result.Error ?? _loc.GetString("WindowsDownloadFailed");
                StatusMessage = string.Empty;
                return;
            }

            DownloadState = DownloadWorkflowState.Inspecting;
            StatusMessage = _loc.GetString("WindowsDownloadInspecting");
            var inspection = await _inspector.InspectAsync(result.FilePath, _downloadCts.Token);

            if (!inspection.Success)
            {
                DownloadState = DownloadWorkflowState.Failed;
                DownloadError = inspection.Error ?? _loc.GetString("WindowsDownloadInspectionFailed");
                StatusMessage = string.Empty;
                return;
            }

            var project = _projectService.Current;
            if (project != null)
            {
                project.Source.IsoPath = result.FilePath;
                project.Source.SourceType = "OfficialDownload";
                project.Source.Sha256 = inspection.Sha256;
                project.Source.Architecture = inspection.Architecture;
                project.Source.WindowsVersion = inspection.Build;
                project.Source.ImageIndexes = inspection.Indexes.ToList();
                project.Source.ImageInspectionStatus = "Valid";
                project.Source.ChecksumCalculated = true;
                project.Source.Language = SelectedLanguage?.Locale ?? SelectedRelease?.Language ?? string.Empty;
                if (inspection.Indexes.Count > 0) project.Source.SelectedImageIndex = inspection.Indexes[0].Index;
                await _projectService.SaveCurrentAsync();
            }

            DownloadState = DownloadWorkflowState.Completed;
            StatusMessage = string.Format(_loc.GetString("WindowsDownloadCompleted"), result.FilePath);
            await ValidateAsync(_projectService.Current!, CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            DownloadState = DownloadWorkflowState.Cancelled;
            StatusMessage = _loc.GetString("WindowsDownloadCancelled");
        }
        catch (Exception ex)
        {
            DownloadState = DownloadWorkflowState.Failed;
            DownloadError = ex.Message;
            StatusMessage = string.Empty;
        }
        finally
        {
            _downloadCts?.Dispose();
            _downloadCts = null;
        }
    }

    [RelayCommand]
    private void CancelDownload()
    {
        if (_downloadCts != null && !_downloadCts.IsCancellationRequested)
        {
            DownloadState = DownloadWorkflowState.Cancelling;
            _downloadCts.Cancel();
        }
    }
}