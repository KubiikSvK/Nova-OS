using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels.Wizard;
using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage.Pickers;

namespace NovaOS.Builder.ViewModels.Wizard;

/// <summary>
/// Wizard step for building the ISO image.
/// </summary>
public partial class BuildIsoWizardStep : WizardStepBase
{
    private readonly IProjectService _projectService;
    private readonly IWindowsImageInspector _inspector;
    private readonly INavigationService _navigation;
    private readonly ILocalizationService _loc;
    private bool _mountedByUs;

    public override WizardStep StepId => WizardStep.BuildIso;

    public override string DisplayTitle => _loc.GetString("WizardStepBuildIso.Text");

    [ObservableProperty] public partial string OutputDirectory { get; set; } = string.Empty;
    [ObservableProperty] public partial string OutputFileName { get; set; } = "NovaOS.iso";
    [ObservableProperty] public partial string VolumeLabel { get; set; } = "NOVA_OS";
    [ObservableProperty] public partial bool IsBuilding { get; set; }
    [ObservableProperty] public partial double Progress { get; set; }
    [ObservableProperty] public partial string StatusMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial string OutputPath { get; set; } = string.Empty;
    [ObservableProperty] public partial string OutputSha256 { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Error { get; set; }

    public BuildIsoWizardStep(IProjectService projectService, IWindowsImageInspector inspector, INavigationService navigation, ILocalizationService loc)
    {
        _projectService = projectService;
        _inspector = inspector;
        _navigation = navigation;
        _loc = loc;

        var p = projectService.Current;
        if (p != null && !string.IsNullOrWhiteSpace(p.Output.OutputDirectory)) OutputDirectory = p.Output.OutputDirectory;
        if (p != null && !string.IsNullOrWhiteSpace(p.Output.OutputFileName)) OutputFileName = p.Output.OutputFileName;

        StatusMessage = _loc.GetString("StatusIdle.Text");
    }

    public override async Task OnEnterAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        var p = project;
        if (p != null && !string.IsNullOrWhiteSpace(p.Output.OutputDirectory)) OutputDirectory = p.Output.OutputDirectory;
        if (p != null && !string.IsNullOrWhiteSpace(p.Output.OutputFileName)) OutputFileName = p.Output.OutputFileName;

        await ValidateAsync(project, cancellationToken);
    }

    public override async Task OnExitAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(OutputDirectory))
        {
            project.Output.OutputDirectory = OutputDirectory;
            project.Output.OutputFileName = OutputFileName;
        }
        await _projectService.SaveCurrentAsync();
    }

    public override async Task<bool> ValidateAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        ValidationError = null;
        Error = null;

        var hasSource = !string.IsNullOrWhiteSpace(project.Source.IsoPath) &&
                        File.Exists(project.Source.IsoPath) &&
                        project.Source.ChecksumCalculated &&
                        !string.IsNullOrWhiteSpace(project.Source.Sha256) &&
                        project.Source.ImageIndexes?.Count > 0;

        var hasOutput = !string.IsNullOrWhiteSpace(OutputDirectory);

        IsValid = hasSource && hasOutput;

        if (!hasSource)
        {
            ValidationError = _loc.GetString("ValidationNoSource.Message");
        }
        else if (!hasOutput)
        {
            ValidationError = _loc.GetString("ValidationNoOutput.Message");
        }

        return IsValid;
    }

    public override void Reset()
    {
        base.Reset();
        OutputDirectory = string.Empty;
        OutputFileName = "NovaOS.iso";
        VolumeLabel = "NOVA_OS";
        IsBuilding = false;
        Progress = 0;
        StatusMessage = _loc.GetString("StatusIdle.Text");
        OutputPath = string.Empty;
        OutputSha256 = string.Empty;
        Error = null;
        _mountedByUs = false;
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
        await ValidateAsync(_projectService.Current!, CancellationToken.None);
    }

    [RelayCommand]
    private async Task BuildAsync()
    {
        if (IsBuilding) return;
        var project = _projectService.Current;
        if (project == null) { Error = "No project."; return; }
        if (string.IsNullOrWhiteSpace(project.Source.IsoPath) || !File.Exists(project.Source.IsoPath)) { Error = _loc.GetString("ValidationNoSource.Message"); return; }
        if (string.IsNullOrWhiteSpace(OutputDirectory)) { Error = _loc.GetString("ValidationNoOutput.Message"); return; }

        Directory.CreateDirectory(OutputDirectory);
        Error = null;
        IsBuilding = true;
        Progress = 0;
        StatusMessage = _loc.GetString("StatusPreparingWorkspace.Text");
        string? mountPoint = null;
        string? workDir = null;
        _mountedByUs = false;
        try
        {
            workDir = Path.Combine(Path.GetTempPath(), "NovaOS_Build_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workDir);

            // 1. Mount source ISO
            StatusMessage = _loc.GetString("StatusMountingSource.Text");
            Progress = 5;
            if (project.Source.IsoPath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))
            {
                var drive = await RunPowerShellAsync($"(Mount-DiskImage -ImagePath '{project.Source.IsoPath}' -PassThru | Get-Volume).DriveLetter");
                drive = drive.Trim();
                if (string.IsNullOrEmpty(drive)) throw new InvalidOperationException(_loc.GetString("ErrorMountFailed.Text"));
                mountPoint = drive + ":\\";
                _mountedByUs = true;
            }
            else
            {
                mountPoint = Path.GetDirectoryName(project.Source.IsoPath)!;
            }

            // 2. Copy ISO contents to work dir (robocopy exit codes 0-7 are success)
            StatusMessage = _loc.GetString("StatusCopyingFiles.Text");
            Progress = 15;
            var robocopyExit = await RunProcessExitCodeAsync("robocopy", $"'{mountPoint}' '{workDir}' /E /NFL /NDL /NJH /NJS /NC /NS /NP");
            if (robocopyExit >= 8) throw new InvalidOperationException($"robocopy failed with exit code {robocopyExit}.");
            if (project.Source.IsoPath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase)) { await DismountAsync(project.Source.IsoPath); mountPoint = null; _mountedByUs = false; }

            // 3. Mount install.wim offline (index 1 default; use first index found)
            var wimPath = Path.Combine(workDir, "sources", File.Exists(Path.Combine(workDir, "sources", "install.wim")) ? "install.wim" : "install.esd");
            if (!File.Exists(wimPath)) throw new InvalidOperationException(_loc.GetString("ErrorWimNotFound.Text"));

            var mountWim = Path.Combine(workDir, "wim_mount");
            Directory.CreateDirectory(mountWim);
            StatusMessage = _loc.GetString("StatusMountingWim.Text");
            Progress = 25;
            var imageIndex = project.Source.SelectedImageIndex > 0 ? project.Source.SelectedImageIndex : 1;
            await RunDismAsync($"/Mount-Image /ImageFile:\"{wimPath}\" /Index:{imageIndex} /MountDir:\"{mountWim}\"");

            // 4. Apply profile-based registry/config (offline). Protected components remain untouched.
            StatusMessage = _loc.GetString("StatusApplyingProfile.Text");
            Progress = 40;
            await ApplyProfileOfflineAsync(mountWim, project.Configuration.SelectedProfile);

            // 4a. Write post-install tweak marker so Welcome applies remaining debloat/optimization
            var tweakMarker = Path.Combine(mountWim, "Windows", "NovaTweaks.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(tweakMarker)!);
            await File.WriteAllTextAsync(tweakMarker, project.Configuration.SelectedProfile.ToString());

            // 5a. Inject Autounattend.xml for offline local-account OOBE
            StatusMessage = _loc.GetString("StatusProvisioningComponents.Text");
            Progress = 50;
            await InjectUnattendAsync(workDir);

            // 5b. Provision Welcome + Control Center MSIX if present
            Progress = 55;
            await ProvisionNovaComponentsAsync(mountWim);

            // 5c. Inject SetupComplete.cmd one-time launcher
            Progress = 58;
            await InjectSetupCompleteAsync(mountWim);

            // 6. Commit image
            StatusMessage = _loc.GetString("StatusCommittingImage.Text");
            Progress = 70;
            await RunDismAsync($"/Unmount-Image /MountDir:\"{mountWim}\" /Commit");

            // 7. Create ISO with oscdimg
            StatusMessage = _loc.GetString("StatusCreatingIso.Text");
            Progress = 80;
            var oscdimg = @"C:\Program Files (x86)\Windows Kits\10\Assessment and Deployment Kit\Deployment Tools\amd64\Oscdimg\oscdimg.exe";
            if (!File.Exists(oscdimg)) throw new InvalidOperationException(_loc.GetString("ErrorOscdimgNotFound.Text"));
            var outputPath = Path.Combine(OutputDirectory, OutputFileName);
            var bootData = Path.Combine(workDir, "boot", "etfsboot.com");
            var efiBoot = Path.Combine(workDir, "efi", "microsoft", "boot", "efisys.bin");
            var args = $"-m -o -u2 -udfver102 -bootdata:2#p0,e,b\"{bootData}\"#pEF,e,b\"{efiBoot}\" \"{workDir}\" \"{outputPath}\"";
            await RunProcessAsync(oscdimg, args, s => { });

            if (!File.Exists(outputPath)) throw new InvalidOperationException(_loc.GetString("ErrorIsoCreationFailed.Text"));

            // 8. SHA256 of output
            StatusMessage = _loc.GetString("StatusVerifyingOutput.Text");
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
                ConfigurationSummary = $"Profile: {project.Configuration.SelectedProfile}"
            };
            project.History.Add(manifest);
            project.Status = BuildProjectStatus.BuildCompleted;
            project.Output.OutputDirectory = OutputDirectory;
            project.Output.OutputFileName = OutputFileName;
            await _projectService.SaveCurrentAsync();

            OutputPath = outputPath;
            Progress = 100;
            StatusMessage = _loc.GetString("StatusBuildCompleted.Text");
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            StatusMessage = _loc.GetString("StatusBuildFailed.Text");
            // attempt cleanup mounts
            try { if (_mountedByUs) await DismountAsync(project.Source.IsoPath); } catch { }
        }
        finally
        {
            IsBuilding = false;
            if (workDir != null) try { Directory.Delete(workDir, true); } catch { }
        }

        await ValidateAsync(_projectService.Current!, CancellationToken.None);
    }

    private async Task ApplyProfileOfflineAsync(string mountDir, NovaProfile profile)
    {
        // Only safe, documented offline tweaks. Protected components (Defender, Firewall, WU, servicing, recovery) are never touched.
        // Writes a marker file into the image so Welcome/ControlCenter can read profile selection.
        var marker = Path.Combine(mountDir, "Windows", "NovaProfile.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(marker)!);
        await File.WriteAllTextAsync(marker, profile.ToString());

        // Apply NØVA branding into the offline image.
        var project = _projectService.Current;
        if (project?.Branding.ApplyWallpaper == true && !string.IsNullOrWhiteSpace(project.Branding.WallpaperPath) && File.Exists(project.Branding.WallpaperPath))
        {
            var destWallpaper = Path.Combine(mountDir, "Windows", "Web", "Wallpaper", "NovaOS", "wallpaper.jpg");
            Directory.CreateDirectory(Path.GetDirectoryName(destWallpaper)!);
            File.Copy(project.Branding.WallpaperPath, destWallpaper, overwrite: true);
            // Set default wallpaper via registry offline (NTUSER.DAT not mounted here; marker for Welcome app)
            var brandingMarker = Path.Combine(mountDir, "Windows", "NovaBranding.txt");
            await File.WriteAllTextAsync(brandingMarker, $"Brand={project.Branding.BrandName}\nAccent={project.Branding.AccentColorHex}\nWallpaper=Windows\\Web\\Wallpaper\\NovaOS\\wallpaper.jpg");
        }
        else
        {
            var brandingMarker = Path.Combine(mountDir, "Windows", "NovaBranding.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(brandingMarker)!);
            await File.WriteAllTextAsync(brandingMarker, $"Brand=NØVA OS\nAccent=#7C3AED");
        }
    }

    private async Task InjectUnattendAsync(string workDir)
    {
        var src = Path.Combine(AppContext.BaseDirectory, "Assets", "Unattend", "Autounattend.xml");
        if (!File.Exists(src))
            src = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Unattend", "Autounattend.xml");
        if (!File.Exists(src))
            throw new FileNotFoundException("Autounattend.xml not found for injection.");
        var dest = Path.Combine(workDir, "Autounattend.xml");
        File.Copy(src, dest, overwrite: true);
        await Task.CompletedTask;
    }

    private async Task InjectSetupCompleteAsync(string mountDir)
    {
        var src = Path.Combine(AppContext.BaseDirectory, "Assets", "SetupComplete.cmd");
        if (!File.Exists(src))
            src = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "SetupComplete.cmd");
        if (!File.Exists(src))
            throw new FileNotFoundException("SetupComplete.cmd not found for injection.");
        var destDir = Path.Combine(mountDir, "Windows", "Setup", "Scripts");
        Directory.CreateDirectory(destDir);
        File.Copy(src, Path.Combine(destDir, "SetupComplete.cmd"), overwrite: true);
        await Task.CompletedTask;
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