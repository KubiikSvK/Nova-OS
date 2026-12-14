using System.Diagnostics;
using System.Text.Json;

namespace NovaOS.ControlCenter.Services;

public sealed class SystemMonitorService : ISystemMonitorService
{
    public async Task<SystemHealthSnapshot> GetSnapshotAsync(CancellationToken ct = default)
    {
        var cpu = await RunPowerShellAsync("(Get-CimInstance Win32_Processor | Measure-Object -Property LoadPercentage -Average).Average", ct);
        var ram = await RunPowerShellAsync("$m=Get-CimInstance Win32_OperatingSystem; [math]::Round(($m.TotalVisibleMemorySize-$m.FreePhysicalMemory)/1MB,2)", ct);
        var ramTotal = await RunPowerShellAsync("$m=Get-CimInstance Win32_OperatingSystem; [math]::Round($m.TotalVisibleMemorySize/1MB,2)", ct);
        var cpuName = await RunPowerShellAsync("(Get-CimInstance Win32_Processor | Select-Object -First 1 -ExpandProperty Name).Trim()", ct);
        var gpuName = await RunPowerShellAsync("(Get-CimInstance Win32_VideoController | Select-Object -First 1 -ExpandProperty Name).Trim()", ct);
        var disk = await RunPowerShellAsync("$d=Get-PSDrive C; [math]::Round($d.Used/1GB,2)", ct);
        var diskTotal = await RunPowerShellAsync("$d=Get-PSDrive C; [math]::Round(($d.Used+$d.Free)/1GB,2)", ct);

        double.TryParse(cpu, out var cpuPct);
        double.TryParse(ram, out var ramUsed);
        double.TryParse(ramTotal, out var ramTot);
        double.TryParse(disk, out var diskUsed);
        double.TryParse(diskTotal, out var diskTot);

        var recs = new List<string>();
        if (cpuPct > 80) recs.Add("High CPU usage — check background processes.");
        if (ramTot > 0 && ramUsed / ramTot > 0.85) recs.Add("RAM nearly full — consider closing apps or adding memory.");
        if (diskTot > 0 && diskUsed / diskTot > 0.9) recs.Add("Disk almost full — free up space.");
        if (recs.Count == 0) recs.Add("System health looks good.");

        var grade = (cpuPct < 50 && ramUsed / Math.Max(ramTot, 1) < 0.7) ? "Excellent" : (cpuPct < 80) ? "Good" : "Needs attention";

        return new SystemHealthSnapshot(cpuPct, 0, ramUsed, ramTot, 0, 0, 0, diskUsed, diskTot, cpuName, gpuName, grade, recs);
    }

    public async Task<IReadOnlyList<StartupItem>> GetStartupItemsAsync(CancellationToken ct = default)
    {
        var output = await RunPowerShellAsync("Get-CimInstance Win32_StartupCommand | Select-Object Name,Command,Location | ConvertTo-Json", ct);
        var items = new List<StartupItem>();
        try
        {
            using var doc = JsonDocument.Parse(output);
            var arr = doc.RootElement.ValueKind == JsonValueKind.Array ? doc.RootElement.EnumerateArray() : new[] { doc.RootElement }.AsEnumerable();
            foreach (var el in arr)
            {
                items.Add(new StartupItem(
                    el.TryGetProperty("Name", out var n) ? n.GetString() ?? "" : "",
                    el.TryGetProperty("Command", out var c) ? c.GetString() ?? "" : "",
                    el.TryGetProperty("Location", out var l) ? l.GetString() ?? "" : "",
                    true,
                    "Medium"));
            }
        }
        catch { }
        return items;
    }

    public Task DisableStartupItemAsync(StartupItem item, CancellationToken ct = default)
    {
        // Best-effort: remove from Run registry
        return RunPowerShellAsync($"Remove-ItemProperty -Path 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Run' -Name '{item.Name}' -ErrorAction SilentlyContinue", ct).ContinueWith(_ => { });
    }

    public async Task<IReadOnlyList<TweakDrift>> CheckTweakDriftAsync(CancellationToken ct = default)
    {
        var drifts = new List<TweakDrift>();
        // Check a few key tweaks
        var consumerFeatures = await RunPowerShellAsync("(Get-ItemProperty -Path 'HKLM:\\SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent' -Name 'DisableWindowsConsumerFeatures' -ErrorAction SilentlyContinue).DisableWindowsConsumerFeatures", ct);
        if (consumerFeatures.Trim() != "1")
            drifts.Add(new TweakDrift("disable-consumer-features", "Disable consumer features", "1", consumerFeatures.Trim(), true));
        var telemetry = await RunPowerShellAsync("(Get-ItemProperty -Path 'HKLM:\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection' -Name 'AllowTelemetry' -ErrorAction SilentlyContinue).AllowTelemetry", ct);
        if (telemetry.Trim() != "0")
            drifts.Add(new TweakDrift("disable-telemetry", "Disable telemetry", "0", telemetry.Trim(), true));
        return drifts;
    }

    public Task RepairTweakDriftAsync(TweakDrift drift, CancellationToken ct = default)
    {
        return RunPowerShellAsync(@"
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\CloudContent' -Name 'DisableWindowsConsumerFeatures' -Value 1 -Type DWord -Force -ErrorAction SilentlyContinue;
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\DataCollection' -Name 'AllowTelemetry' -Value 0 -Type DWord -Force -ErrorAction SilentlyContinue;
        ", ct).ContinueWith(_ => { });
    }

    public async Task<IReadOnlyList<BloatwareItem>> DetectBloatwareAsync(CancellationToken ct = default)
    {
        var output = await RunPowerShellAsync("Get-AppxPackage | Where-Object {$_.Name -match 'Xbox|Skype|Teams|OneDrive|BingNews|BingWeather|Maps|Zune|Feedback|GetHelp|YourPhone|People'} | Select-Object Name,PackageFullName | ConvertTo-Json", ct);
        var items = new List<BloatwareItem>();
        try
        {
            using var doc = JsonDocument.Parse(output);
            var arr = doc.RootElement.ValueKind == JsonValueKind.Array ? doc.RootElement.EnumerateArray() : new[] { doc.RootElement }.AsEnumerable();
            foreach (var el in arr)
            {
                var name = el.TryGetProperty("Name", out var n) ? n.GetString() ?? "" : "";
                items.Add(new BloatwareItem(name, name, "Unnecessary pre-installed app", true));
            }
        }
        catch { }
        return items;
    }

    public Task RemoveBloatwareAsync(BloatwareItem item, CancellationToken ct = default)
    {
        return RunPowerShellAsync($"Get-AppxPackage '{item.PackageName}' | Remove-AppxPackage -ErrorAction SilentlyContinue", ct).ContinueWith(_ => { });
    }

    private static async Task<string> RunPowerShellAsync(string command, CancellationToken ct)
    {
        try
        {
            var psi = new ProcessStartInfo("powershell.exe", $"-NoProfile -NonInteractive -Command \"{command}\"") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
            using var p = Process.Start(psi);
            if (p == null) return "";
            var output = await p.StandardOutput.ReadToEndAsync(ct);
            await p.WaitForExitAsync(ct);
            return output;
        }
        catch { return ""; }
    }
}
EOF
echo done