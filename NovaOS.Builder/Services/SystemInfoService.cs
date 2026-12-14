using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

public class SystemInfoService : ISystemInfoService
{
    private HostSystemInfo? _cachedInfo;
    private DateTime _lastHardwareRefresh = DateTime.MinValue;
    private static readonly TimeSpan HardwareCacheDuration = TimeSpan.FromHours(1);

    [StructLayout(LayoutKind.Sequential)]
    private class MEMORYSTATUSEX
    {
        public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

    public HostSystemInfo GetHostSystemInfo()
    {
        return GetHostSystemInfoInternal();
    }

    public Task<HostSystemInfo> GetHostSystemInfoAsync()
    {
        return Task.Run(GetHostSystemInfoInternal);
    }

    private HostSystemInfo GetHostSystemInfoInternal()
    {

        // OS
        info.Architecture = RuntimeInformation.ProcessArchitecture.ToString();
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            if (key != null)
            {
                info.OsEdition = key.GetValue("ProductName")?.ToString() ?? "Unavailable";
                var displayVersion = key.GetValue("DisplayVersion")?.ToString();
                var build = key.GetValue("CurrentBuild")?.ToString();
                if (!string.IsNullOrEmpty(displayVersion)) info.OsVersion = displayVersion;
                else info.OsVersion = "Unavailable";
                if (!string.IsNullOrEmpty(build)) info.OsBuild = build;
                else info.OsBuild = "Unavailable";
            }
            else
            {
                info.OsEdition = "Unavailable";
                info.OsVersion = "Unavailable";
                info.OsBuild = "Unavailable";
            }
        }
        catch { info.OsEdition = info.OsVersion = info.OsBuild = "Unavailable"; }

        // Activation
        try
        {
            using var slp = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SoftwareProtectionPlatform");
            if (slp != null)
            {
                var status = slp.GetValue("BackupProductKeyDefault")?.ToString();
                info.ActivationStatus = string.IsNullOrEmpty(status) ? "Unavailable" : "Key present";
            }
            else info.ActivationStatus = "Unavailable";
        }
        catch { info.ActivationStatus = "Unavailable"; }

        // CPU model
        try
        {
            info.CpuModel = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "Unavailable";
            if (string.IsNullOrWhiteSpace(info.CpuModel)) info.CpuModel = "Unavailable";
        }
        catch { info.CpuModel = "Unavailable"; }

        // Logical processors
        info.LogicalProcessors = Environment.ProcessorCount;

        // Combined PowerShell Query for Performance
        try
        {
            // We use LoadPercentage from Win32_Processor which is instant,
            // instead of Get-Counter which requires a sample interval.
            var script = @"
$ErrorActionPreference = 'SilentlyContinue'
$proc = Get-CimInstance Win32_Processor
$gpus = Get-CimInstance Win32_VideoController
$bb = Get-CimInstance Win32_BaseBoard
$bios = Get-CimInstance Win32_BIOS
$tpm = Get-Tpm
$mp = Get-MpComputerStatus
$fw = Get-NetFirewallProfile -Profile Domain,Public,Private | Where-Object { $_.Enabled -eq $false }

$result = @{
    Cores = ($proc | Measure-Object -Property NumberOfCores -Sum).Sum
    CpuUsage = ($proc | Measure-Object -Property LoadPercentage -Average).Average
    GpuNames = @($gpus | Select-Object -ExpandProperty Name)
    GpuVram = @($gpus | Select-Object -ExpandProperty AdapterRAM)
    MbMfg = $bb.Manufacturer
    MbModel = $bb.Product
    BiosMfg = $bios.Manufacturer
    BiosVer = $bios.SMBIOSBIOSVersion
    TpmPresent = $tpm.TpmPresent
    TpmVer = $tpm.ManufacturerVersion
    Defender = $mp.AntivirusEnabled
    FirewallDisabledCount = ($fw | Measure-Object).Count
}
$result | ConvertTo-Json -Compress
";
            var json = RunPowerShell(script);
            if (!string.IsNullOrWhiteSpace(json))
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.TryGetProperty("Cores", out var coresProp) && coresProp.TryGetInt32(out var cores) && cores > 0)
                    info.PhysicalCores = cores;
                else
                    info.PhysicalCores = info.LogicalProcessors;

                if (root.TryGetProperty("CpuUsage", out var usageProp) && usageProp.TryGetDouble(out var usage))
                    info.CpuUsagePercent = Math.Round(Math.Clamp(usage, 0, 100), 1);

                if (root.TryGetProperty("GpuNames", out var gpusProp))
                {
                    if (gpusProp.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in gpusProp.EnumerateArray())
                        {
                            var name = item.GetString();
                            if (!string.IsNullOrEmpty(name)) info.GpuModels.Add(name);
                        }
                    }
                    else if (gpusProp.ValueKind == JsonValueKind.String)
                    {
                        var name = gpusProp.GetString();
                        if (!string.IsNullOrEmpty(name)) info.GpuModels.Add(name);
                    }
                }

                if (root.TryGetProperty("GpuVram", out var vramProp))
                {
                    if (vramProp.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in vramProp.EnumerateArray())
                        {
                            if (item.ValueKind == JsonValueKind.Number && item.TryGetInt64(out var v)) info.GpuVramBytes.Add(v);
                            else if (item.ValueKind == JsonValueKind.String && long.TryParse(item.GetString(), out var vs)) info.GpuVramBytes.Add(vs);
                        }
                    }
                    else if (vramProp.ValueKind == JsonValueKind.Number && vramProp.TryGetInt64(out var v))
                    {
                        info.GpuVramBytes.Add(v);
                    }
                }

                if (root.TryGetProperty("MbMfg", out var mbMfgProp)) info.MotherboardManufacturer = mbMfgProp.GetString() ?? "Unavailable";
                if (root.TryGetProperty("MbModel", out var mbModelProp)) info.MotherboardModel = mbModelProp.GetString() ?? "Unavailable";
                if (root.TryGetProperty("BiosMfg", out var biosMfgProp)) info.BiosManufacturer = biosMfgProp.GetString() ?? "Unavailable";
                if (root.TryGetProperty("BiosVer", out var biosVerProp)) info.BiosVersion = biosVerProp.GetString() ?? "Unavailable";

                if (root.TryGetProperty("TpmPresent", out var tpmPProp)) info.TpmPresent = tpmPProp.GetBoolean();
                if (root.TryGetProperty("TpmVer", out var tpmVProp)) info.TpmVersion = tpmVProp.GetString() ?? "Unavailable";
                info.TpmStatus = info.TpmPresent ? "Present" : "Not present";

                if (root.TryGetProperty("Defender", out var defProp)) info.DefenderStatus = (defProp.ValueKind == JsonValueKind.True || (defProp.ValueKind == JsonValueKind.String && defProp.GetString() == "True")) ? "Enabled" : "Disabled";
                if (root.TryGetProperty("FirewallDisabledCount", out var fwProp) && fwProp.TryGetInt32(out var fwCount)) info.FirewallStatus = fwCount == 0 ? "Enabled" : "Disabled";
            }
        }
        catch
        {
            info.PhysicalCores = info.LogicalProcessors;
            info.MotherboardManufacturer = info.MotherboardModel = info.BiosManufacturer = info.BiosVersion = "Unavailable";
            info.TpmPresent = false; info.TpmVersion = "Unavailable"; info.TpmStatus = "Unavailable";
            info.DefenderStatus = info.FirewallStatus = "Unavailable";
        }

        if (info.GpuModels.Count == 0) info.GpuModels.Add("Unavailable");
        while (info.GpuVramBytes.Count < info.GpuModels.Count) info.GpuVramBytes.Add(0);

        // RAM via GlobalMemoryStatusEx
        try
        {
            var ms = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(ms))
            {
                info.TotalRamBytes = (long)ms.ullTotalPhys;
                info.AvailableRamBytes = (long)ms.ullAvailPhys;
                info.UsedRamBytes = Math.Max(0, info.TotalRamBytes - info.AvailableRamBytes);
                info.RamUsagePercent = info.TotalRamBytes > 0 ? Math.Round((double)info.UsedRamBytes / info.TotalRamBytes * 100, 1) : 0;
            }
        }
        catch { }

        // Drives
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                if (!d.IsReady) continue;
                info.Drives.Add(new DriveInfoModel
                {
                    Name = d.Name,
                    Model = d.VolumeLabel,
                    TotalBytes = d.TotalSize,
                    FreeBytes = d.AvailableFreeSpace
                });
                if (string.IsNullOrWhiteSpace(info.Drives[^1].Model)) info.Drives[^1].Model = "Unavailable";
            }
        }
        catch { }

        // Firmware mode & Secure Boot
        try
        {
            using var sbKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
            if (sbKey != null)
            {
                info.FirmwareMode = "UEFI";
                var val = sbKey.GetValue("UEFISecureBootEnabled");
                if (val != null) info.SecureBootEnabled = Convert.ToInt32(val) == 1;
            }
            else
            {
                var fw = Environment.GetEnvironmentVariable("firmware_type");
                info.FirmwareMode = string.Equals(fw, "UEFI", StringComparison.OrdinalIgnoreCase) ? "UEFI" : "Legacy";
            }
        }
        catch { info.FirmwareMode = "Unavailable"; }

        return info;
    }

    private static string RunPowerShell(string command)
    {
        try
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
            using var p = Process.Start(psi);
            if (p == null) return string.Empty;
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(10000);
            return output;
        }
        catch { return string.Empty; }
    }
}