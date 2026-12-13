using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using System.IO;

namespace NovaOS.Builder.ViewModels;

public enum DownloadWorkflowState
{
    Idle,
    Resolving,
    Downloading,
    Cancelling,
    Cancelled,
    Inspecting,
    Completed,
    Failed
}

public partial class WindowsDownloadViewModel : ObservableObject
{
    private readonly IFidoProvider _fido;
    private readonly IWindowsIsoDownloadService _downloader;
    private readonly IWindowsImageInspector _inspector;
    private readonly IProjectService _projectService;
    private readonly ILocalizationService _localization;

    private CancellationTokenSource? _cts;

    [ObservableProperty] public partial System.Collections.ObjectModel.ObservableCollection<WindowsDownloadOption> Releases { get; set; } = new();
    [ObservableProperty] public partial WindowsDownloadOption? SelectedRelease { get; set; }
    [ObservableProperty] public partial System.Collections.ObjectModel.ObservableCollection<WindowsLanguageOption> AvailableLanguages { get; set; } = new(WindowsLanguageOption.Supported);
    [ObservableProperty] public partial WindowsLanguageOption? SelectedLanguage { get; set; }
    [ObservableProperty] public partial string DestinationDirectory { get; set; } = string.Empty;
    [ObservableProperty] public partial string DestinationFileName { get; set; } = "NovaOS.iso";
    [ObservableProperty] public partial DownloadWorkflowState State { get; set; } = DownloadWorkflowState.Idle;
    [ObservableProperty] public partial double ProgressPercent { get; set; }
    [ObservableProperty] public partial long BytesReceived { get; set; }
    [ObservableProperty] public partial long? TotalBytes { get; set; }
    [ObservableProperty] public partial string SpeedText { get; set; } = string.Empty;
    [ObservableProperty] public partial string EtaText { get; set; } = string.Empty;
    [ObservableProperty] public partial string StatusMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Error { get; set; }

    public bool IsBusy => State is DownloadWorkflowState.Resolving or DownloadWorkflowState.Downloading or DownloadWorkflowState.Cancelling or DownloadWorkflowState.Inspecting;
    public bool CanDownload => !IsBusy && SelectedRelease != null && !string.IsNullOrWhiteSpace(DestinationDirectory);

    public WindowsDownloadViewModel(IFidoProvider fido, IWindowsIsoDownloadService downloader, IWindowsImageInspector inspector, IProjectService projectService, ILocalizationService localization)
    {
        _fido = fido;
        _downloader = downloader;
        _inspector = inspector;
        _projectService = projectService;
        _localization = localization;
        SelectedLanguage = WindowsLanguageOption.Supported.FirstOrDefault(l =>
            l.Locale == (_projectService.Current?.Source?.Language ?? "en-US"))
            ?? WindowsLanguageOption.Supported.First();
    }

    partial void OnStateChanged(DownloadWorkflowState value)
    {
        OnPropertyChanged(nameof(IsBusy));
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
    private async Task LoadReleasesAsync()
    {
        StatusMessage = _localization.GetString("WindowsDownloadLoadingReleases");
        var list = await Task.Run(() => WindowsProductProfile.Supported.Select(p => new WindowsDownloadOption
        {
            Id = p.Id,
            Product = p.Product,
            Version = p.Version,
            Architecture = p.Architecture,
            Language = WindowsLanguageOption.Supported.FirstOrDefault()?.FidoLanguage ?? "English",
            DisplayName = p.DisplayName,
            Source = "Microsoft",
        }).ToList());
        Releases.Clear();
        foreach (var r in list) Releases.Add(r);
        StatusMessage = string.Format(_localization.GetString("WindowsDownloadReleasesLoaded"), Releases.Count);
    }

    [RelayCommand]
    private async Task BrowseDestinationAsync()
    {
        var picker = new Windows.Storage.Pickers.FolderPicker();
        picker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary;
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
        if (SelectedRelease == null) { StatusMessage = _localization.GetString("WindowsDownloadSelectRelease"); return; }
        if (string.IsNullOrWhiteSpace(DestinationDirectory)) { StatusMessage = _localization.GetString("WindowsDownloadChooseDestination"); return; }
        if (IsBusy) return;

        Error = null;
        ProgressPercent = 0;
        BytesReceived = 0;
        TotalBytes = null;
        SpeedText = string.Empty;
        EtaText = string.Empty;
        _cts = new CancellationTokenSource();

        try
        {
            // Resolve URL via Fido
            State = DownloadWorkflowState.Resolving;
            StatusMessage = _localization.GetString("WindowsDownloadResolving");
            var fidoResult = await _fido.ResolveUrlAsync(
                SelectedRelease.Product,
                string.IsNullOrWhiteSpace(SelectedRelease.Edition) ? "Pro" : SelectedRelease.Edition,
                SelectedLanguage?.FidoLanguage ?? SelectedRelease.Language,
                SelectedRelease.Architecture,
                _cts.Token);

            if (_cts.IsCancellationRequested) { State = DownloadWorkflowState.Cancelled; StatusMessage = _localization.GetString("WindowsDownloadCancelled"); return; }

            if (!fidoResult.Success || string.IsNullOrWhiteSpace(fidoResult.Url))
            {
                State = DownloadWorkflowState.Failed;
                Error = fidoResult.Error ?? _localization.GetString("WindowsDownloadResolveFailed");
                StatusMessage = string.Empty;
                return;
            }

            // Download
            State = DownloadWorkflowState.Downloading;
            StatusMessage = _localization.GetString("WindowsDownloadDownloading");
            var progress = new Progress<WindowsIsoDownloadProgress>(p =>
            {
                BytesReceived = p.BytesReceived;
                TotalBytes = p.TotalBytes;
                ProgressPercent = p.Percent ?? 0;
                SpeedText = p.SpeedBytesPerSec > 0 ? $"{p.SpeedBytesPerSec / 1024 / 1024:0.00} MB/s" : string.Empty;
                EtaText = p.Eta.HasValue && p.Eta.Value > TimeSpan.Zero ? $"ETA {p.Eta.Value:mm\\:ss}" : string.Empty;
            });

            var result = await _downloader.DownloadAsync(fidoResult.Url, DestinationDirectory, DestinationFileName, progress, _cts.Token);

            if (result.Status == WindowsIsoDownloadStatus.Cancelled)
            {
                State = DownloadWorkflowState.Cancelled;
                StatusMessage = _localization.GetString("WindowsDownloadCancelled");
                return;
            }

            if (!result.Success || string.IsNullOrWhiteSpace(result.FilePath))
            {
                State = DownloadWorkflowState.Failed;
                Error = result.Error ?? _localization.GetString("WindowsDownloadFailed");
                StatusMessage = string.Empty;
                return;
            }

            // Inspect
            State = DownloadWorkflowState.Inspecting;
            StatusMessage = _localization.GetString("WindowsDownloadInspecting");
            var inspection = await _inspector.InspectAsync(result.FilePath, _cts.Token);

            if (!inspection.Success)
            {
                State = DownloadWorkflowState.Failed;
                Error = inspection.Error ?? _localization.GetString("WindowsDownloadInspectionFailed");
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

            State = DownloadWorkflowState.Completed;
            StatusMessage = string.Format(_localization.GetString("WindowsDownloadCompleted"), result.FilePath);
        }
        catch (OperationCanceledException)
        {
            State = DownloadWorkflowState.Cancelled;
            StatusMessage = _localization.GetString("WindowsDownloadCancelled");
        }
        catch (Exception ex)
        {
            State = DownloadWorkflowState.Failed;
            Error = ex.Message;
            StatusMessage = string.Empty;
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        if (_cts != null && !_cts.IsCancellationRequested)
        {
            State = DownloadWorkflowState.Cancelling;
            _cts.Cancel();
        }
    }
}