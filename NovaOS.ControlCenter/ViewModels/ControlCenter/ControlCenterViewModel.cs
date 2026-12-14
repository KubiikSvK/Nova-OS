using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NovaOS.ControlCenter.Services;
using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;

namespace NovaOS.ControlCenter.ViewModels.ControlCenter;

public partial class ControlCenterViewModel : ObservableObject
{
    private readonly ISystemMonitorService _monitor;
    private CancellationTokenSource? _cts;

    [ObservableProperty] private SystemHealthSnapshot? _snapshot;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private double _refreshIntervalSeconds = 5;

    public ObservableCollection<StartupItem> StartupItems { get; } = new();
    public ObservableCollection<TweakDrift> TweakDrifts { get; } = new();
    public ObservableCollection<BloatwareItem> Bloatware { get; } = new();

    public ControlCenterViewModel(ISystemMonitorService monitor)
    {
        _monitor = monitor;
        _ = RefreshAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsBusy = true;
        StatusMessage = "Collecting system health...";
        try
        {
            Snapshot = await _monitor.GetSnapshotAsync();
            StatusMessage = $"Health: {Snapshot.HealthGrade}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task LoadStartupItemsAsync()
    {
        IsBusy = true;
        StatusMessage = "Loading startup items...";
        try
        {
            var items = await _monitor.GetStartupItemsAsync();
            StartupItems.Clear();
            foreach (var i in items) StartupItems.Add(i);
            StatusMessage = $"{StartupItems.Count} startup items found.";
        }
        catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task DisableStartupItemAsync(StartupItem item)
    {
        await _monitor.DisableStartupItemAsync(item);
        StartupItems.Remove(item);
        StatusMessage = $"Disabled: {item.Name}";
    }

    [RelayCommand]
    private async Task CheckTweakDriftAsync()
    {
        IsBusy = true;
        StatusMessage = "Checking tweak drift...";
        try
        {
            var drifts = await _monitor.CheckTweakDriftAsync();
            TweakDrifts.Clear();
            foreach (var d in drifts) TweakDrifts.Add(d);
            StatusMessage = drifts.Count > 0 ? $"{drifts.Count} tweak(s) drifted." : "All tweaks intact.";
        }
        catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task RepairTweakDriftAsync(TweakDrift drift)
    {
        await _monitor.RepairTweakDriftAsync(drift);
        TweakDrifts.Remove(drift);
        StatusMessage = $"Repaired: {drift.Name}";
    }

    [RelayCommand]
    private async Task DetectBloatwareAsync()
    {
        IsBusy = true;
        StatusMessage = "Scanning for bloatware...";
        try
        {
            var items = await _monitor.DetectBloatwareAsync();
            Bloatware.Clear();
            foreach (var i in items) Bloatware.Add(i);
            StatusMessage = $"{Bloatware.Count} bloatware item(s) found.";
        }
        catch (Exception ex) { StatusMessage = $"Error: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task RemoveBloatwareAsync(BloatwareItem item)
    {
        await _monitor.RemoveBloatwareAsync(item);
        Bloatware.Remove(item);
        StatusMessage = $"Removed: {item.DisplayName}";
    }

    [RelayCommand]
    private void StartAutoRefresh()
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _ = AutoRefreshLoopAsync(_cts.Token);
    }

    [RelayCommand]
    private void StopAutoRefresh()
    {
        _cts?.Cancel();
        _cts = null;
    }

    private async Task AutoRefreshLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await RefreshAsync();
            try { await Task.Delay(TimeSpan.FromSeconds(RefreshIntervalSeconds), ct); } catch (TaskCanceledException) { break; }
        }
    }
}
EOF
echo done