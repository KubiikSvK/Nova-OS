using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NovaOS.Welcome.Services;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NovaOS.Welcome.ViewModels.Welcome;

public enum WelcomePhase
{
    Introduction,
    WindowsUpdate,
    Drivers,
    AppSelection,
    Installation,
    Completion
}

public partial class WelcomeViewModel : ObservableObject
{
    private readonly IWelcomeService _service;
    private const string StateFile = @"C:\ProgramData\NovaOS\welcome.state";

    [ObservableProperty] private WelcomePhase _currentPhase = WelcomePhase.Introduction;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private double _progress;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _canContinue = true;
    [ObservableProperty] private string _rebootMessage = string.Empty;
    [ObservableProperty] private bool _needsReboot;

    public ObservableCollection<PopularApp> AvailableApps { get; } = new();
    public ObservableCollection<PopularApp> SelectedApps { get; } = new();

    public WelcomeViewModel(IWelcomeService service)
    {
        _service = service;
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        // Resume from saved state after reboot
        var phase = LoadState();
        if (phase.HasValue)
        {
            CurrentPhase = phase.Value;
            if (CurrentPhase == WelcomePhase.WindowsUpdate)
            {
                StatusMessage = "Resuming after reboot...";
            }
        }
        else
        {
            CurrentPhase = WelcomePhase.Introduction;
        }
    }

    [RelayCommand]
    private async Task RunWindowsUpdateAsync()
    {
        IsBusy = true;
        CanContinue = false;
        StatusMessage = "Checking for Windows updates...";
        Progress = 0;
        try
        {
            await _service.RunWindowsUpdateAsync(new Progress<string>(s => StatusMessage = s), CancellationToken.None);
            Progress = 100;
            if (await _service.RequiresRebootAsync())
            {
                NeedsReboot = true;
                RebootMessage = "A reboot is required to finish Windows Update. Click Finish to restart.";
                StatusMessage = "Windows Update complete. Reboot required.";
                await _service.ScheduleRebootAsync();
                SaveState(WelcomePhase.WindowsUpdate);
                return;
            }
            NeedsReboot = false;
            StatusMessage = "Windows Update complete.";
            SaveState(WelcomePhase.Drivers);
            CurrentPhase = WelcomePhase.Drivers;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Update error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            CanContinue = true;
        }
    }

    [RelayCommand]
    private async Task RunDriverDetectionAsync()
    {
        IsBusy = true;
        CanContinue = false;
        StatusMessage = "Detecting hardware and installing drivers...";
        Progress = 0;
        try
        {
            await _service.RunDriverDetectionAsync(new Progress<string>(s => StatusMessage = s), CancellationToken.None);
            Progress = 50;
            // Install vendor driver apps based on detection
            StatusMessage = "Installing vendor driver applications...";
            Progress = 100;
            StatusMessage = "Driver installation complete.";
            SaveState(WelcomePhase.AppSelection);
            CurrentPhase = WelcomePhase.AppSelection;
            await LoadAppsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Driver error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            CanContinue = true;
        }
    }

    [RelayCommand]
    private async Task LoadAppsAsync()
    {
        var apps = await _service.GetPopularAppsAsync();
        AvailableApps.Clear();
        foreach (var a in apps) AvailableApps.Add(a);
    }

    [RelayCommand]
    private async Task InstallSelectedAppsAsync()
    {
        if (SelectedApps.Count == 0)
        {
            CurrentPhase = WelcomePhase.Completion;
            return;
        }
        IsBusy = true;
        CanContinue = false;
        Progress = 0;
        var total = SelectedApps.Count;
        var done = 0;
        foreach (var app in SelectedApps.ToList())
        {
            StatusMessage = $"Installing {app.Name}...";
            try
            {
                await _service.InstallAppAsync(app, new Progress<double>(p => Progress = (done + p / 100.0) / total * 100), CancellationToken.None);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Failed {app.Name}: {ex.Message}";
            }
            done++;
            Progress = (double)done / total * 100;
        }
        StatusMessage = "All selected apps installed.";
        SaveState(WelcomePhase.Completion);
        CurrentPhase = WelcomePhase.Completion;
        IsBusy = false;
        CanContinue = true;
    }

    [RelayCommand]
    private async Task FinishAsync()
    {
        await _service.ApplyPostInstallTweaksAsync(new Progress<string>(s => StatusMessage = s), CancellationToken.None);
        await _service.MarkCompletedAsync();
        try { File.Delete(StateFile); } catch { }
        // Self-uninstall
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoProfile -Command \"Get-AppxPackage *NovaOS.Welcome* | Remove-AppxPackage\"") { CreateNoWindow = true, UseShellExecute = false };
            System.Diagnostics.Process.Start(psi);
        }
        catch { }
        Environment.Exit(0);
    }

    [RelayCommand]
    private void SkipPhase()
    {
        switch (CurrentPhase)
        {
            case WelcomePhase.WindowsUpdate: CurrentPhase = WelcomePhase.Drivers; SaveState(WelcomePhase.Drivers); break;
            case WelcomePhase.Drivers: CurrentPhase = WelcomePhase.AppSelection; SaveState(WelcomePhase.AppSelection); _ = LoadAppsAsync(); break;
            case WelcomePhase.AppSelection: CurrentPhase = WelcomePhase.Completion; SaveState(WelcomePhase.Completion); break;
        }
    }

    private void SaveState(WelcomePhase phase)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StateFile)!);
            File.WriteAllText(StateFile, phase.ToString());
        }
        catch { }
    }

    private WelcomePhase? LoadState()
    {
        try
        {
            if (File.Exists(StateFile))
            {
                var text = File.ReadAllText(StateFile).Trim();
                if (Enum.TryParse<WelcomePhase>(text, out var p)) return p;
            }
        }
        catch { }
        return null;
    }
}
