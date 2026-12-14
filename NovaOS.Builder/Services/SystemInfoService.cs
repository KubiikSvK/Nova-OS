using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

public class SystemInfoService : ISystemInfoService
{
    private readonly object _lock = new();
    private HostSystemInfo? _cachedStaticInfo;
    private HostSystemInfo? _cachedDynamicInfo;
    private DateTime _lastStaticRefresh = DateTime.MinValue;
    private DateTime _lastDynamicRefresh = DateTime.MinValue;
    private readonly TimeSpan _staticCacheTtl = TimeSpan.FromDays(1); // Static info valid for 1 day
    private readonly TimeSpan _dynamicCacheTtl = TimeSpan.FromSeconds(30); // Dynamic info valid for 30 seconds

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
        return GetHostSystemInfoAsync().GetAwaiter().GetResult();
    }

    public async Task<HostSystemInfo> GetHostSystemInfoAsync()
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;
            bool staticStale = _cachedStaticInfo == null || (now - _lastStaticRefresh) > _staticCacheTtl;
            bool dynamicStale = _cachedDynamicInfo == null || (now - _lastDynamicRefresh) > _dynamicCacheTtl;

            if (!staticStale && !dynamicStale)
            {
                return MergeInfo(_cachedStaticInfo!, _cachedDynamicInfo!);
            }

            if (staticStale)
            {
                _cachedStaticInfo = await GetStaticSystemInfoAsync().ConfigureAwait(false);
                _lastStaticRefresh = now;
            }

            if (dynamicStale)
            {
                _cachedDynamicInfo = await GetDynamicSystemInfoAsync().ConfigureAwait(false);
                _lastDynamicRefresh = now;
            }

            return MergeInfo(_cachedStaticInfo!, _cachedDynamicInfo!);
        }
    }

    public void RefreshCache()
    {
        RefreshCacheAsync().GetAwaiter().GetResult();
    }

    public async Task RefreshCacheAsync()
    {
        lock (_lock)
        {
            _cachedStaticInfo = null;
            _cachedDynamicInfo = null;
            _lastStaticRefresh = DateTime.MinValue;
            _lastDynamicRefresh = DateTime.MinValue;
        }

        await GetHostSystemInfoAsync().ConfigureAwait(false);
    }

    private async Task<HostSystemInfo> GetStaticSystemInfoAsync()
    {
        var info = new HostSystemInfo();

        // OS - Fast registry access
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            if (key != null)
            {
                info.OsEdition = key.GetValue("ProductName")?.ToString() ?? "Unknown";
                var displayVersion = key.GetValue("DisplayVersion")?.ToString();
                var build = key.GetValue("CurrentBuild")?.ToString();
                info.OsVersion = displayVersion ?? "Unknown";
                info.OsBuild = build ?? "Unknown";
            }
        }
        catch { info.OsEdition = info.OsVersion = info.OsBuild = "Unknown"; }

        // Architecture
        info.Architecture = RuntimeInformation.ProcessArchitecture.ToString();

        // CPU Model - Fast env variable
        try
        {
            info.CpuModel = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "Unknown";
            if (string.IsNullOrWhiteSpace(info.CpuModel)) info.CpuModel = "Unknown";
        }
        catch { info.CpuModel = "Unknown"; }

        // Logical Processors - Fast
        info.LogicalProcessors = Environment.ProcessorCount;

        // Physical Cores - Single PowerShell call
        try
        {
            var cpuInfo = await RunPowerShellAsync("Get-CimInstance Win32_Processor | Select-Object -ExpandProperty NumberOfCores | Measure-Object -Sum | Select-Object -ExpandProperty Sum").ConfigureAwait(false);
            if (int.TryParse(cpuInfo.Trim(), out var cores) && cores > 0) info.PhysicalCores = cores;
            else info.PhysicalCores = info.LogicalProcessors;
        }
        catch { info.PhysicalCores = info.LogicalProcessors; }

        // RAM Total - P/Invoke (fast)
        try
        {
            var ms = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(ms))
            {
                info.TotalRamBytes = (long)ms.ullTotalPhys;
            }
        }
        catch { info.TotalRamBytes = 0; }

        // Drives - Fast .NET API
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
                if (string.IsNullOrWhiteSpace(info.Drives[^1].Model)) info.Drives[^1].Model = "Unknown";
            }
        }
        catch { }

        // GPU - Single PowerShell call for all GPU info
        try
        {
            var gpuScript = @"
                $gpus = Get-CimInstance Win32_VideoController
                $names = $gpus | Select-Object -ExpandProperty Name
                $vrams = $gpus | Select-Object -ExpandProperty AdapterRAM
                $result = @{
                    Names = $names
                    Vrams = $vrams
                }
                $result | ConvertTo-Json -Compress
            ";
            var gpuJson = await RunPowerShellAsync(gpuScript).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(gpuJson))
            {
                using var doc = JsonDocument.Parse(gpuJson);
                if (doc.RootElement.TryGetProperty("Names", out var namesProp) && namesProp.ValueKind == JsonValueKind.Array)
                {
                    foreach (var name in namesProp.EnumerateArray())
                    {
                        var n = name.GetString();
                        if (!string.IsNullOrEmpty(n) && !info.GpuModels.Contains(n)) info.GpuModels.Add(n);
                    }
                }
                if (doc.RootElement.TryGetProperty("Vrams", out var vramsProp) && vramsProp.ValueKind == JsonValueKind.Array)
                {
                    int idx = 0;
                    foreach (var vram in vramsProp.EnumerateArray())
                    {
                        if (vram.ValueKind == JsonValueKind.Number && vram.TryGetInt64(out var bytes) && bytes > 0)
                        {
                            if (idx < info.GpuVramBytes.Count) info.GpuVramBytes[idx] = bytes;
                            else
                            {
                                while (info.GpuVramBytes.Count < idx) info.GpuVramBytes.Add(0);
                                info.GpuVramBytes.Add(bytes);
                            }
                        }
                        idx++;
                    }
                }
            }
        }
        catch { }
        if (info.GpuModels.Count == 0) info.GpuModels.Add("Unknown");
        while (info.GpuVramBytes.Count < info.GpuModels.Count) info.GpuVramBytes.Add(0);

        // Motherboard / BIOS - Single PowerShell call
        try
        {
            var mbScript = @"
                $mb = Get-CimInstance Win32_BaseBoard
                $bios = Get-CimInstance Win32_BIOS
                $result = @{
                    MbMfg = $mb.Manufacturer
                    MbModel = $mb.Product
                    BiosMfg = $bios.Manufacturer
                    BiosVer = $bios.SMBIOSBIOSVersion
                }
                $result | ConvertTo-Json -Compress
            ";
            var mbJson = await RunPowerShellAsync(mbScript).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(mbJson))
            {
                using var doc = JsonDocument.Parse(mbJson);
                info.MotherboardManufacturer = doc.RootElement.GetProperty("MbMfg").GetString() ?? "Unknown";
                info.MotherboardModel = doc.RootElement.GetProperty("MbModel").GetString() ?? "Unknown";
                info.BiosManufacturer = doc.RootElement.GetProperty("BiosMfg").GetString() ?? "Unknown";
                info.BiosVersion = doc.RootElement.GetProperty("BiosVer").GetString() ?? "Unknown";
            }
        }
        catch { info.MotherboardManufacturer = info.MotherboardModel = info.BiosManufacturer = info.BiosVersion = "Unknown"; }

        // Firmware mode - Fast registry
        try
        {
            using var sbKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
            info.FirmwareMode = sbKey != null ? "UEFI" : "Legacy";
        }
        catch { info.FirmwareMode = "Unknown"; }

        // Secure Boot - Fast registry
        try
        {
            using var sbKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
            if (sbKey != null)
            {
                var val = sbKey.GetValue("UEFISecureBootEnabled");
                if (val != null) info.SecureBootEnabled = Convert.ToInt32(val) == 1;
            }
        }
        catch { }

        // TPM - Single PowerShell call
        try
        {
            var tpmScript = @"
                $tpm = Get-Tpm
                $result = @{
                    Present = $tpm.TpmPresent
                    Version = if ($tpm.TpmPresent) { $tpm.ManufacturerVersion } else { 'Unknown' }
                }
                $result | ConvertTo-Json -Compress
            ";
            var tpmJson = await RunPowerShellAsync(tpmScript).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(tpmJson))
            {
                using var doc = JsonDocument.Parse(tpmJson);
                info.TpmPresent = doc.RootElement.GetProperty("Present").GetBoolean();
                info.TpmVersion = doc.RootElement.GetProperty("Version").GetString() ?? "Unknown";
                info.TpmStatus = info.TpmPresent ? "Present" : "Not present";
            }
        }
        catch { info.TpmPresent = false; info.TpmVersion = "Unknown"; info.TpmStatus = "Unknown"; }

        // Activation
        try
        {
            using var slp = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SoftwareProtectionPlatform");
            if (slp != null)
            {
                var status = slp.GetValue("BackupProductKeyDefault")?.ToString();
                info.ActivationStatus = string.IsNullOrEmpty(status) ? "Unknown" : "Key present";
            }
            else info.ActivationStatus = "Unknown";
        }
        catch { info.ActivationStatus = "Unknown"; }

        return info;
    }

    private async Task<HostSystemInfo> GetDynamicSystemInfoAsync()
    {
        var info = new HostSystemInfo();

        // CPU Usage - Single PowerShell call
        try
        {
            var cpuUsage = await RunPowerShellAsync("(Get-Counter '\\Processor(_Total)\\% Processor Time' -SampleInterval 1 -MaxSamples 1).CounterSamples.CookedValue").ConfigureAwait(false);
            if (double.TryParse(cpuUsage.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var u))
                info.CpuUsagePercent = Math.Round(Math.Clamp(u, 0, 100), 1);
            else
                info.CpuUsagePercent = 0;
        }
        catch { info.CpuUsagePercent = 0; }

        // RAM Usage - P/Invoke (fast)
        try
        {
            var ms = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(ms))
            {
                info.AvailableRamBytes = (long)ms.ullAvailPhys;
                info.UsedRamBytes = Math.Max(0, info.TotalRamBytes - info.AvailableRamBytes);
                info.RamUsagePercent = info.TotalRamBytes > 0 ? Math.Round((double)info.UsedRamBytes / info.TotalRamBytes * 100, 1) : 0;
            }
            else
            {
                info.TotalRamBytes = 0;
                info.AvailableRamBytes = 0;
                info.UsedRamBytes = 0;
            }
        }
        catch { info.TotalRamBytes = info.AvailableRamBytes = info.UsedRamBytes = 0; }

        // Defender - Single PowerShell call
        try
        {
            var def = await RunPowerShellAsync("Get-MpComputerStatus | Select-Object -ExpandProperty AntivirusEnabled").ConfigureAwait(false);
            info.DefenderStatus = def.Trim().Equals("True", StringComparison.OrdinalIgnoreCase) ? "Enabled" : "Disabled";
        }
        catch { info.DefenderStatus = "Unknown"; }

        // Firewall - Single PowerShell call
        try
        {
            var fw = await RunPowerShellAsync("(Get-NetFirewallProfile -Profile Domain,Public,Private | Where-Object { $_.Enabled -eq $false } | Measure-Object).Count").ConfigureAwait(false);
            info.FirewallStatus = fw.Trim() == "0" ? "Enabled" : "Disabled";
        }
        catch { info.FirewallStatus = "Unknown"; }

        return info;
    }

    private static HostSystemInfo MergeInfo(HostSystemInfo staticInfo, HostSystemInfo dynamicInfo)
    {
        var result = new HostSystemInfo
        {
            // Static
            OsEdition = staticInfo.OsEdition,
            OsVersion = staticInfo.OsVersion,
            OsBuild = staticInfo.OsBuild,
            Architecture = staticInfo.Architecture,
            ActivationStatus = staticInfo.ActivationStatus,
            CpuModel = staticInfo.CpuModel,
            PhysicalCores = staticInfo.PhysicalCores,
            LogicalProcessors = staticInfo.LogicalProcessors,
            TotalRamBytes = staticInfo.TotalRamBytes,
            Drives = staticInfo.Drives,
            GpuModels = staticInfo.GpuModels,
            GpuVramBytes = staticInfo.GpuVramBytes,
            MotherboardManufacturer = staticInfo.MotherboardManufacturer,
            MotherboardModel = staticInfo.MotherboardModel,
            BiosManufacturer = staticInfo.BiosManufacturer,
            BiosVersion = staticInfo.BiosVersion,
            FirmwareMode = staticInfo.FirmwareMode,
            SecureBootEnabled = staticInfo.SecureBootEnabled,
            TpmPresent = staticInfo.TpmPresent,
            TpmVersion = staticInfo.TpmVersion,
            TpmStatus = staticInfo.TpmStatus,
            // Dynamic
            CpuUsagePercent = dynamicInfo.CpuUsagePercent,
            AvailableRamBytes = dynamicInfo.AvailableRamBytes,
            UsedRamBytes = dynamicInfo.UsedRamBytes,
            RamUsagePercent = dynamicInfo.RamUsagePercent,
            DefenderStatus = dynamicInfo.DefenderStatus,
            FirewallStatus = dynamicInfo.FirewallStatus
        };

        // Fallback for dynamic RAM if static wasn't populated
        if (result.TotalRamBytes == 0 && dynamicInfo.TotalRamBytes > 0)
        {
            result.TotalRamBytes = dynamicInfo.TotalRamBytes;
        }

        return result;
    }

    private static async Task<string> RunPowerShellAsync(string command)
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
            var output = await p.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
            await p.WaitForExitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
            return output;
        }
        catch { return string.Empty; }
    }
}