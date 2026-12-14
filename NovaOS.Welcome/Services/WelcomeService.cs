using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Text.Json;
using Microsoft.Win32;

namespace NovaOS.Welcome.Services;

public sealed class WelcomeService : IWelcomeService
{
    private const string MarkerFile = @"C:\ProgramData\NovaOS\welcome.completed";
    private const string StateFile = @"C:\ProgramData\NovaOS\welcome.state";

    public Task<bool> IsFirstRunAsync() => Task.FromResult(!File.Exists(MarkerFile));

    public Task MarkCompletedAsync()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(MarkerFile)!);
        File.WriteAllText(MarkerFile, DateTime.UtcNow.ToString("O"));
        return Task.CompletedTask;
    }

    public Task<bool> IsNetworkAvailableAsync()
    {
        try { return Task.FromResult(NetworkInterface.GetIsNetworkAvailable()); }
        catch { return Task.FromResult(false); }
    }

    public Task<bool> RequiresRebootAsync()
    {
        // Check common reboot-required registry keys
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
            if (key != null) return Task.FromResult(true);
            using var key2 = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Session Manager");
            var pending = key2?.GetValue("PendingFileRenameOperations") as string[];
            if (pending != null && pending.Length > 0) return Task.FromResult(true);
        }
        catch { }
        return Task.FromResult(false);
    }

    public Task ScheduleRebootAsync()
    {
        try
        {
            Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 10 /c \"NØVA OS: Rebooting to apply updates...\"") { CreateNoWindow = true, UseShellExecute = false });
        }
        catch { }
        return Task.CompletedTask;
    }

    public async Task RunDriverDetectionAsync(IProgress<string>? progress, CancellationToken ct)
    {
        progress?.Report("Scanning hardware for missing drivers...");
        await RunProcessAsync("pnputil.exe", "/scan-devices", progress, ct);
        progress?.Report("Detecting GPU vendor via WMI...");
        var gpuVendor = await DetectGpuVendorAsync();
        progress?.Report($"Detected GPU vendor: {gpuVendor}");
        progress?.Report("Driver scan complete.");
    }

    private static async Task<string> DetectGpuVendorAsync()
    {
        try
        {
            var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"(Get-CimInstance Win32_VideoController | Select-Object -First 1 -ExpandProperty Name)\"") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
            using var p = Process.Start(psi);
            if (p == null) return "Unknown";
            var output = await p.StandardOutput.ReadToEndAsync();
            await p.WaitForExitAsync();
            var name = output.Trim().ToLowerInvariant();
            if (name.Contains("nvidia")) return "NVIDIA";
            if (name.Contains("amd") || name.Contains("radeon")) return "AMD";
            if (name.Contains("intel")) return "Intel";
            return "Unknown";
        }
        catch { return "Unknown"; }
    }

    public async Task RunWindowsUpdateAsync(IProgress<string>? progress, CancellationToken ct)
    {
        progress?.Report("Checking for Windows updates...");
        await RunPowerShellAsync("Install-Module PSWindowsUpdate -Force -ErrorAction SilentlyContinue; Get-WUInstall -AcceptAll -AutoReboot:$false -ErrorAction SilentlyContinue", progress, ct);
        progress?.Report("Windows Update complete.");
    }

    public async Task ApplyPostInstallTweaksAsync(IProgress<string>? progress, CancellationToken ct)
    {
        progress?.Report("Applying post-install tweaks...");
        var brandingMarker = @"C:\Windows\NovaBranding.txt";
        if (File.Exists(brandingMarker))
        {
            var content = await File.ReadAllTextAsync(brandingMarker, ct);
            progress?.Report($"Branding: {content.Split('\n').FirstOrDefault()}");
        }
        var tweakMarker = @"C:\Windows\NovaTweaks.txt";
        var profile = File.Exists(tweakMarker) ? await File.ReadAllTextAsync(tweakMarker, ct) : "Everyday";
        progress?.Report($"Applying profile: {profile}");
        await RunPowerShellAsync(@"
            Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent' -Name 'AccentColorMenu' -Value 0x00ED3A7C -ErrorAction SilentlyContinue;
            # Disable consumer features / suggested apps
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' -Name 'DisableWindowsConsumerFeatures' -Value 1 -Type DWord -Force -ErrorAction SilentlyContinue;
            # Disable OneDrive auto-start
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\OneDrive' -Name 'DisableFileSyncNGSC' -Value 1 -Type DWord -Force -ErrorAction SilentlyContinue;
            # Disable telemetry (basic)
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DataCollection' -Name 'AllowTelemetry' -Value 0 -Type DWord -Force -ErrorAction SilentlyContinue;
            Write-Host 'Post-install tweaks applied';
        ", progress, ct);
        progress?.Report("Post-install tweaks complete.");
    }

    public Task<IReadOnlyList<PopularApp>> GetPopularAppsAsync()
    {
        var apps = new List<PopularApp>
        {
            // ── Drivers & Vendor Apps ────────────────────────────────
            new("nvidia", "NVIDIA App", "NVIDIA driver and game optimization", "https://www.nvidia.com/Download/index.aspx", "Nvidia.GeForceExperience", "Drivers"),
            new("amd", "AMD Adrenalin", "AMD driver and performance tuning", "https://www.amd.com/en/support", "AMD.AMDSoftware", "Drivers"),
            new("intel", "Intel Driver & Support Assistant", "Intel driver updates", "https://www.intel.com/content/www/us/en/support/detect.html", "Intel.IntelDriverAndSupportAssistant", "Drivers"),
            new("realtek", "Realtek Audio Console", "Realtek audio driver management", "https://www.realtek.com/en/downloads", null, "Drivers"),

            // ── Gaming clients ──────────────────────────────────────
            new("steam", "Steam", "PC gaming platform by Valve", "https://cdn.akamai.steamstatic.com/client/installer/SteamSetup.exe", "Valve.Steam", "Gaming"),
            new("epic", "Epic Games Launcher", "Epic Games store", "https://launcher-public-service-prod06.ol.epicgames.com/launcher/api/installer/download/EpicGamesLauncherInstaller.msi", "EpicGames.EpicGamesLauncher", "Gaming"),
            new("gog", "GOG Galaxy", "DRM-free gaming platform", "https://webinstallers.gog.com/GOG_Galaxy_2.0.exe", "GOG.Galaxy", "Gaming"),
            new("ea", "EA App", "Electronic Arts launcher", "https://origin-a.akamaihd.net/EA-Desktop-Client-Download/installer-releases/EAappInstaller.exe", "ElectronicArts.EADesktop", "Gaming"),
            new("ubisoft", "Ubisoft Connect", "Ubisoft game launcher", "https://ubi.li/4vxt9", "Ubisoft.Connect", "Gaming"),
            new("battlenet", "Battle.net", "Blizzard game launcher", "https://www.battle.net/download/getInstallerForGame?os=win&installer=Battle.net-Setup.exe", "Blizzard.BattleNet", "Gaming"),
            new("xbox", "Xbox App", "Xbox PC gaming", "https://www.xbox.com/en-US/apps/xbox-app-for-pc", "Microsoft.XboxApp", "Gaming"),
            new("rockstar", "Rockstar Games Launcher", "Rockstar game launcher", "https://gamedownloads-rockstargames-com.akamaized.net/public/launcher/Installer.exe", null, "Gaming"),

            // ── Streaming / broadcasting ────────────────────────────
            new("obs", "OBS Studio", "Streaming and recording", "https://github.com/obsproject/obs-studio/releases/latest/download/OBS-Studio-Installer.exe", "OBSProject.OBSStudio", "Streaming"),
            new("streamelements", "StreamElements", "Streaming tools and alerts", "https://streamelements.com/se-live/download", null, "Streaming"),
            new("streamlabs", "Streamlabs Desktop", "Streaming with built-in alerts", "https://streamlabs.com/download", "Streamlabs.StreamlabsOBS", "Streaming"),
            new("discord", "Discord", "Voice, video, text chat", "https://discord.com/api/download?platform=win", "Discord.Discord", "Communication"),
            new("teamspeak", "TeamSpeak", "Voice communication", "https://files.teamspeak-services.com/releases/client/3.6.2/TeamSpeak3-Client-win64-3.6.2.exe", null, "Communication"),
            new("mumble", "Mumble", "Low-latency voice chat", "https://github.com/mumble-voip/mumble/releases/latest/download/mumble-1.4.288.x64.msi", null, "Communication"),

            // ── Browsers ────────────────────────────────────────────
            new("firefox", "Mozilla Firefox", "Fast, private browser", "https://download.mozilla.org/?product=firefox-latest&os=win64&lang=en-US", "Mozilla.Firefox", "Browsers"),
            new("chrome", "Google Chrome", "Popular web browser", "https://dl.google.com/chrome/install/latest/GoogleChromeStandaloneEnterprise64.msi", "Google.Chrome", "Browsers"),
            new("brave", "Brave Browser", "Privacy-focused browser", "https://laptop-updates.brave.com/latest/winx64", "Brave.Brave", "Browsers"),
            new("opera", "Opera GX", "Gaming browser", "https://www.opera.com/download/get/?partner=www&product=Opera+GX&os=windows", "Opera.OperaGX", "Browsers"),
            new("vivaldi", "Vivaldi", "Customizable browser", "https://vivaldi.com/download/", "VivaldiTechnologies.Vivaldi", "Browsers"),

            // ── Email ───────────────────────────────────────────────
            new("thunderbird", "Mozilla Thunderbird", "Free email client", "https://download.mozilla.org/?product=thunderbird-latest&os=win64&lang=en-US", "Mozilla.Thunderbird", "Email"),
            new("emclient", "eM Client", "Email and calendar", "https://www.emclient.com/download", null, "Email"),

            // ── Utilities ───────────────────────────────────────────
            new("7zip", "7-Zip", "File archiver", "https://www.7-zip.org/a/7z2408-x64.exe", "7zip.7zip", "Utilities"),
            new("winrar", "WinRAR", "File archiver", "https://www.rarlab.com/rar/winrar-x64-701.exe", "RARLab.WinRAR", "Utilities"),
            new("totalcommander", "Total Commander", "Advanced file manager", "https://www.ghisler.com/amazons3.php?file=tcmd1103x64.exe", null, "Utilities"),
            new("revo", "Revo Uninstaller", "Advanced uninstaller", "https://www.revouninstaller.com/download-freeware/", null, "Utilities"),
            new("ccleaner", "CCleaner", "System cleaner", "https://download.ccleaner.com/ccsetup624.exe", "Piriform.CCleaner", "Utilities"),
            new("everything", "Everything", "Instant file search", "https://www.voidtools.com/Everything-1.4.1.1024.x64-Setup.exe", "voidtools.Everything", "Utilities"),
            new("powertoys", "PowerToys", "Windows productivity", "https://github.com/microsoft/PowerToys/releases/latest/download/PowerToysUserSetup.exe", "Microsoft.PowerToys", "Utilities"),
            new("sharex", "ShareX", "Screenshot tool", "https://github.com/ShareX/ShareX/releases/latest/download/ShareX-16.1.0-setup.exe", "ShareX.ShareX", "Utilities"),
            new("vlc", "VLC Media Player", "Media player", "https://get.videolan.org/vlc/last/win64/vlc-win64.exe", "VideoLAN.VLC", "Media"),
            new("audacity", "Audacity", "Audio editor", "https://github.com/audacity/audacity/releases/latest/download/audacity-win-3.6.1-64bit.exe", null, "Media"),

            // ── Development ─────────────────────────────────────────
            new("vscode", "Visual Studio Code", "Code editor", "https://code.visualstudio.com/sha/download?build=stable&os=win32-x64-user", "Microsoft.VisualStudioCode", "Development"),
            new("git", "Git for Windows", "Version control", "https://github.com/git-for-windows/git/releases/latest/download/Git-2.45.2-64-bit.exe", "Git.Git", "Development"),
            new("python", "Python", "Programming language", "https://www.python.org/ftp/python/3.12.4/python-3.12.4-amd64.exe", "Python.Python.3.12", "Development"),

            // ── System monitoring ────────────────────────────────────
            new("hwinfo", "HWiNFO", "Hardware monitoring", "https://www.hwinfo.com/files/hwi64_804.exe", null, "Monitoring"),
            new("msiafterburner", "MSI Afterburner", "GPU overclocking", "https://download.msi.com/uti_exe/vga/MSIAfterburnerSetup.zip", null, "Monitoring"),
        };
        return Task.FromResult<IReadOnlyList<PopularApp>>(apps);
    }

    public async Task InstallAppAsync(PopularApp app, IProgress<double>? progress, CancellationToken ct)
    {
        progress?.Report(0);
        if (!string.IsNullOrWhiteSpace(app.WingetId))
        {
            await RunProcessAsync("winget", $"install --id {app.WingetId} --silent --accept-package-agreements --accept-source-agreements", null, ct);
            progress?.Report(100);
            return;
        }
        using var client = new HttpClient();
        var tempPath = Path.Combine(Path.GetTempPath(), $"{app.Id}_installer.exe");
        using var response = await client.GetAsync(app.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var fs = new FileStream(tempPath, FileMode.Create);
        await response.Content.CopyToAsync(fs, ct);
        progress?.Report(50);
        await RunProcessAsync(tempPath, "/S /silent /quiet", null, ct);
        progress?.Report(100);
    }

    private static async Task RunProcessAsync(string file, string args, IProgress<string>? progress, CancellationToken ct)
    {
        try
        {
            var psi = new ProcessStartInfo(file, args) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
            using var p = Process.Start(psi);
            if (p == null) return;
            await p.WaitForExitAsync(ct);
        }
        catch (Exception ex)
        {
            progress?.Report($"Warning: {ex.Message}");
        }
    }

    private static async Task RunPowerShellAsync(string command, IProgress<string>? progress, CancellationToken ct)
    {
        try
        {
            var psi = new ProcessStartInfo("powershell.exe", $"-NoProfile -NonInteractive -Command \"{command}\"") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
            using var p = Process.Start(psi);
            if (p == null) return;
            var output = await p.StandardOutput.ReadToEndAsync(ct);
            progress?.Report(output);
            await p.WaitForExitAsync(ct);
        }
        catch (Exception ex)
        {
            progress?.Report($"Warning: {ex.Message}");
        }
    }
}
