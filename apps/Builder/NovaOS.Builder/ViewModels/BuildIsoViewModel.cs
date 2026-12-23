using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using Windows.Storage.Pickers;

namespace NovaOS.Builder.ViewModels;

public partial class BuildIsoViewModel : ObservableObject
{
    private readonly IProjectService _projectService;
    private readonly IWindowsImageInspector _inspector;
    private readonly INavigationService _navigation;
    private readonly IFidoProcessRunner _runner;
    private bool mountedByUs;

    [ObservableProperty] public partial string OutputDirectory { get; set; } = string.Empty;
    [ObservableProperty] public partial string OutputFileName { get; set; } = "NovaOS.iso";
    [ObservableProperty] public partial string VolumeLabel { get; set; } = "NOVA_OS";
    [ObservableProperty] public partial bool IsBuilding { get; set; }
    [ObservableProperty] public partial double Progress { get; set; }
    [ObservableProperty] public partial string StatusMessage { get; set; } = "Idle";
    [ObservableProperty] public partial string OutputPath { get; set; } = string.Empty;
    [ObservableProperty] public partial string OutputSha256 { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Error { get; set; }

    public BuildIsoViewModel(IProjectService projectService, IWindowsImageInspector inspector, INavigationService navigation, IFidoProcessRunner runner)
    {
        _projectService = projectService;
        _inspector = inspector;
        _navigation = navigation;
        _runner = runner;
        var p = projectService.Current;
        if (p != null && !string.IsNullOrWhiteSpace(p.Output.OutputDirectory)) OutputDirectory = p.Output.OutputDirectory;
        if (p != null && !string.IsNullOrWhiteSpace(p.Output.OutputFileName)) OutputFileName = p.Output.OutputFileName;
    }

    [RelayCommand]
    private async Task BrowseOutputAsync()
    {
        var picker = new FolderPicker();
        picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
        picker.FileTypeFilter.Add("*");
        var hwnd = App.WindowHandle;
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
        var folder = await picker.PickSingleFolderAsync();
        if (folder == null) return;
        OutputDirectory = folder.Path;
        var p = _projectService.Current;
        if (p != null) { p.Output.OutputDirectory = OutputDirectory; await _projectService.SaveCurrentAsync(); }
    }

    [RelayCommand]
    private async Task BuildAsync()
    {
        if (IsBuilding) return;
        var project = _projectService.Current;
        if (project == null) { Error = "No project."; return; }
        if (string.IsNullOrWhiteSpace(project.Source.IsoPath) || !File.Exists(project.Source.IsoPath)) { Error = "Windows source missing."; return; }
        if (string.IsNullOrWhiteSpace(OutputDirectory)) { Error = "Output directory missing."; return; }

        Directory.CreateDirectory(OutputDirectory);
        Error = null;
        IsBuilding = true;
        Progress = 0;
        StatusMessage = "Preparing workspace...";
        string? mountPoint = null;
        string? workDir = null;
        string? mountWim = null;
        mountedByUs = false;
        try
        {
            workDir = Path.Combine(Path.GetTempPath(), "NovaOS_Build_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workDir);

            // 1. Mount source ISO
            StatusMessage = "Mounting source ISO...";
            Progress = 5;
            if (project.Source.IsoPath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))
            {
                var drive = await RunPowerShellAsync($"(Mount-DiskImage -ImagePath '{project.Source.IsoPath}' -PassThru | Get-Volume).DriveLetter");
                drive = drive.Trim();
                if (string.IsNullOrEmpty(drive)) throw new InvalidOperationException("Failed to mount source ISO.");
                mountPoint = drive + ":\\";
                mountedByUs = true;
            }
            else
            {
                mountPoint = Path.GetDirectoryName(project.Source.IsoPath)!;
            }

            // 2. Copy ISO contents to work dir (robocopy exit codes 0-7 are success)
            StatusMessage = "Copying source files...";
            Progress = 15;
            var robocopyExit = await RunProcessExitCodeAsync("robocopy", $"'{mountPoint}' '{workDir}' /E /NFL /NDL /NJH /NJS /NC /NS /NP");
            if (robocopyExit >= 8) throw new InvalidOperationException($"robocopy failed with exit code {robocopyExit}.");
            if (project.Source.IsoPath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase)) { await DismountAsync(project.Source.IsoPath); mountPoint = null; mountedByUs = false; }

            // 3. Mount install.wim offline (index 1 default; use first index found)
            var wimPath = Path.Combine(workDir, "sources", File.Exists(Path.Combine(workDir, "sources", "install.wim")) ? "install.wim" : "install.esd");
            if (!File.Exists(wimPath)) throw new InvalidOperationException("install.wim/esd not found in source.");

            var mountWimPath = Path.Combine(workDir, "wim_mount");
            mountWim = mountWimPath;
            Directory.CreateDirectory(mountWimPath);
            StatusMessage = "Mounting Windows image (DISM)...";
            Progress = 25;
            await RunDismAsync($"/Mount-Image /ImageFile:\"{wimPath}\" /Index:1 /MountDir:\"{mountWim}\"");

            // 4. Apply profile-based registry/config (offline). Protected components remain untouched.
            StatusMessage = "Applying configuration profile...";
            Progress = 40;
            var tweakSummary = await ApplyProfileOfflineAsync(mountWim, project.Configuration.SelectedProfile);

            // 5. Provision Welcome + Control Center MSIX if present
            StatusMessage = "Provisioning NØVA components...";
            Progress = 55;
            await ProvisionNovaComponentsAsync(mountWim);

            // 6. Commit image
            StatusMessage = "Committing Windows image...";
            Progress = 70;
            await RunDismAsync($"/Unmount-Image /MountDir:\"{mountWim}\" /Commit");

            // 7. Create ISO with oscdimg
            StatusMessage = "Creating bootable ISO...";
            Progress = 80;
            var oscdimg = @"C:\Program Files (x86)\Windows Kits\10\Assessment and Deployment Kit\Deployment Tools\amd64\Oscdimg\oscdimg.exe";
            if (!File.Exists(oscdimg)) throw new InvalidOperationException("oscdimg.exe not found.");
            var outputPath = Path.Combine(OutputDirectory, OutputFileName);
            var bootData = Path.Combine(workDir, "boot", "etfsboot.com");
            var efiBoot = Path.Combine(workDir, "efi", "microsoft", "boot", "efisys.bin");
            var args = $"-m -o -u2 -udfver102 -bootdata:2#p0,e,b\"{bootData}\"#pEF,e,b\"{efiBoot}\" \"{workDir}\" \"{outputPath}\"";
            await RunProcessAsync(oscdimg, args, s => { });

            if (!File.Exists(outputPath)) throw new InvalidOperationException("ISO creation failed - output file not created.");

            // 8. SHA256 of output
            StatusMessage = "Verifying output...";
            Progress = 90;
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(outputPath))
            {
                var hash = await sha.ComputeHashAsync(fs);
                OutputSha256 = Convert.ToHexString(hash).ToLowerInvariant();
            }

            // 9. Record manifest
            var manifest = new BuildManifest
            {
                OutputPath = outputPath,
                FileSizeBytes = new FileInfo(outputPath).Length,
                Sha256 = OutputSha256,
                Success = true,
                ConfigurationSummary = tweakSummary
            };
            project.History.Add(manifest);
            project.Status = BuildProjectStatus.BuildCompleted;
            project.Output.OutputDirectory = OutputDirectory;
            project.Output.OutputFileName = OutputFileName;
            await _projectService.SaveCurrentAsync();

            OutputPath = outputPath;
            Progress = 100;
            StatusMessage = "Build completed successfully.";
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            StatusMessage = "Build failed.";
            // cleanup WIM mount on failure
            try { await RunDismAsync($"/Unmount-Image /MountDir:\"{mountWim}\" /Discard"); } catch { }
            // attempt cleanup ISO mount
            try { if (mountedByUs) await DismountAsync(project.Source.IsoPath); } catch { }
        }
        finally
        {
            IsBuilding = false;
            if (workDir != null) try { Directory.Delete(workDir, true); } catch { }
        }
    }


    private async Task<string> ApplyProfileOfflineAsync(string mountDir, NovaProfile profile)
    {
        // Only safe, documented offline tweaks. Protected components (Defender, Firewall, WU, servicing, recovery) are never touched.
        // Writes a marker file into the image so Welcome/ControlCenter can read profile selection.
        var marker = Path.Combine(mountDir, "Windows", "NovaProfile.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(marker)!);
        await File.WriteAllTextAsync(marker, profile.ToString());

        // Apply offline tweaks that have a payload (ProvisionedAppPackagePattern).
        var tweaks = TweakCatalog.ForProfile(profile).ToList();
        var tweakResults = new System.Text.StringBuilder();
        for (var i = 0; i < tweaks.Count; i++)
        {
            var tweak = tweaks[i];
            if (string.IsNullOrWhiteSpace(tweak.ProvisionedAppPackagePattern))
            {
                // Descriptive tweak, no offline payload
                tweakResults.AppendLine($"[SKIP] {tweak.Key}: no offline payload");
                continue;
            }

            StatusMessage = $"Applying offline tweak: {tweak.Name}...";
            Progress = 45 + (50 * (i + 1) / tweaks.Count);

            var applier = new OfflineTweakApplier(mountDir, tweak, _runner);
            var result = await applier.ApplyAsync();

            switch (result.Status)
            {
                case TweakApplicationStatus.Applied:
                    tweakResults.AppendLine($"[APPLIED] {tweak.Key}: package removed");
                    break;
                case TweakApplicationStatus.NotNeeded:
                    tweakResults.AppendLine($"[SKIPPED] {tweak.Key}: package not present");
                    break;
                case TweakApplicationStatus.Failed:
                    var failureMsg = string.IsNullOrEmpty(result.Reason) ? "unknown reason" : result.Reason;
                    tweakResults.AppendLine($"[FAILED] {tweak.Key}: {failureMsg}");
                    throw new InvalidOperationException($"Offline tweak failed: {tweak.Key} - {failureMsg}");
            }
        }

        var profileSummary = $"Profile: {profile}";
        var tweakSummaryText = tweakResults.ToString().Trim();
        if (tweakSummaryText.Length > 0)
        {
            profileSummary += $" | Tweaks: {tweakSummaryText.Replace("\r\n", " | ").Replace("\n", " | ").Replace(" |  ", " | ")}";
        }
        return profileSummary;
    }

    private async Task ProvisionNovaComponentsAsync(string mountDir)
    {
        // Copy Welcome/ControlCenter MSIX if available next to builder; otherwise skip (honest).
        var baseDir = AppContext.BaseDirectory;
        foreach (var name in new[] { "NovaOS.Welcome.msix", "NovaOS.ControlCenter.msix" })
        {
            var src = Path.Combine(baseDir, name);
            if (File.Exists(src))
            {
                var destDir = Path.Combine(mountDir, "Program Files", "NovaOS", "Provision");
                Directory.CreateDirectory(destDir);
                File.Copy(src, Path.Combine(destDir, name), overwrite: true);
            }
        }
        await Task.CompletedTask;
    }

    private static async Task RunDismAsync(string args)
    {
        await RunProcessAsync("dism.exe", args, _ => { });
    }

    private static async Task<int> RunProcessExitCodeAsync(string file, string args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = file,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var p = Process.Start(psi)!;
        await p.StandardOutput.ReadToEndAsync();
        await p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();
        return p.ExitCode;
    }

    private static async Task RunProcessAsync(string file, string args, Action<string> onLine)
    {
        var psi = new ProcessStartInfo
        {
            FileName = file,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var p = Process.Start(psi)!;
        var outTask = p.StandardOutput.ReadToEndAsync();
        var errTask = p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();
        var err = await errTask;
        if (p.ExitCode != 0)
        {
            var o = await outTask;
            throw new InvalidOperationException($"{file} exited {p.ExitCode}: {err}\n{o}");
        }
    }

    private static async Task<string> RunPowerShellAsync(string command)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -Command \"{command}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var p = Process.Start(psi)!;
        var output = await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        return output;
    }

    private static async Task DismountAsync(string isoPath)
    {
        try { await RunPowerShellAsync($"Dismount-DiskImage -ImagePath '{isoPath}'"); } catch { }
    }
}
