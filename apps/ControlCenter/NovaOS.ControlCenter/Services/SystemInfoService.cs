using System.Diagnostics;
using System.Runtime.InteropServices;
using NovaOS.ControlCenter.Models;

namespace NovaOS.ControlCenter.Services;

public class SystemInfoService : ISystemInfoService
{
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
        var info = new HostSystemInfo();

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

        // Physical cores + CPU usage via PowerShell (one invocation)
        try
        {
            var cpuInfo = RunPowerShell("Get-CimInstance Win32_Processor | Select-Object -ExpandProperty NumberOfCores | Measure-Object -Sum | Select-Object -ExpandProperty Sum");
            if (int.TryParse(cpuInfo.Trim(), out var cores) && cores > 0) info.PhysicalCores = cores;
            else info.PhysicalCores = info.LogicalProcessors;
        }
        catch { info.PhysicalCores = info.LogicalProcessors; }

        // CPU usage via PowerShell (no extra dependency)
        try
        {
            var cpuUsage = RunPowerShell("(Get-Counter '\\Processor(_Total)\\% Processor Time' -SampleInterval 1 -MaxSamples 1).CounterSamples.CookedValue");
            if (double.TryParse(cpuUsage.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var u))
                info.CpuUsagePercent = Math.Round(Math.Clamp(u, 0, 100), 1);
            else
                info.CpuUsagePercent = 0;
        }
        catch { info.CpuUsagePercent = 0; }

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
            else
            {
                info.TotalRamBytes = 0;
                info.AvailableRamBytes = 0;
                info.UsedRamBytes = 0;
            }
        }
        catch { info.TotalRamBytes = info.AvailableRamBytes = info.UsedRamBytes = 0; }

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

        // GPU
        try
        {
            var gpuNames = RunPowerShell("Get-CimInstance Win32_VideoController | Select-Object -ExpandProperty Name");
            foreach (var line in gpuNames.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var name = line.Trim();
                if (!string.IsNullOrEmpty(name) && !info.GpuModels.Contains(name)) info.GpuModels.Add(name);
            }
            var vram = RunPowerShell("Get-CimInstance Win32_VideoController | Select-Object -ExpandProperty AdapterRAM");
            var vramLines = vram.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            // Pair by index best-effort
            int idx = 0;
            foreach (var line in vramLines)
            {
                if (long.TryParse(line.Trim(), out var bytes) && bytes > 0)
                {
                    if (idx < info.GpuVramBytes.Count) info.GpuVramBytes[idx] = bytes;
                    else
                    {
                        // ensure list sized
                        while (info.GpuVramBytes.Count < idx) info.GpuVramBytes.Add(0);
                        info.GpuVramBytes.Add(bytes);
                    }
                }
                idx++;
            }
        }
        catch { }
        if (info.GpuModels.Count == 0) info.GpuModels.Add("Unavailable");
        while (info.GpuVramBytes.Count < info.GpuModels.Count) info.GpuVramBytes.Add(0);

        // Motherboard / BIOS
        try
        {
            var mbMfg = RunPowerShell("(Get-CimInstance Win32_BaseBoard).Manufacturer").Trim();
            var mbModel = RunPowerShell("(Get-CimInstance Win32_BaseBoard).Product").Trim();
            info.MotherboardManufacturer = string.IsNullOrEmpty(mbMfg) ? "Unavailable" : mbMfg;
            info.MotherboardModel = string.IsNullOrEmpty(mbModel) ? "Unavailable" : mbModel;
        }
        catch { info.MotherboardManufacturer = info.MotherboardModel = "Unavailable"; }

        try
        {
            var biosMfg = RunPowerShell("(Get-CimInstance Win32_BIOS).Manufacturer").Trim();
            var biosVer = RunPowerShell("(Get-CimInstance Win32_BIOS).SMBIOSBIOSVersion").Trim();
            info.BiosManufacturer = string.IsNullOrEmpty(biosMfg) ? "Unavailable" : biosMfg;
            info.BiosVersion = string.IsNullOrEmpty(biosVer) ? "Unavailable" : biosVer;
        }
        catch { info.BiosManufacturer = info.BiosVersion = "Unavailable"; }

        // Firmware mode
        try
        {
            using var sbKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
            if (sbKey != null)
            {
                info.FirmwareMode = "UEFI";
            }
            else
            {
                // fallback check
                var fw = Environment.GetEnvironmentVariable("firmware_type");
                info.FirmwareMode = string.Equals(fw, "UEFI", StringComparison.OrdinalIgnoreCase) ? "UEFI" : "Legacy";
            }
        }
        catch { info.FirmwareMode = "Unavailable"; }

        // Secure Boot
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

        // TPM
        try
        {
            var tpmOut = RunPowerShell("Get-Tpm | Select-Object -ExpandProperty TpmPresent");
            info.TpmPresent = tpmOut.Trim().Equals("True", StringComparison.OrdinalIgnoreCase);
            if (info.TpmPresent)
            {
                var ver = RunPowerShell("Get-Tpm | Select-Object -ExpandProperty ManufacturerVersion");
                info.TpmVersion = string.IsNullOrWhiteSpace(ver) ? "Unavailable" : ver.Trim();
                info.TpmStatus = "Present";
            }
            else
            {
                info.TpmVersion = "Unavailable";
                info.TpmStatus = "Not present";
            }
        }
        catch { info.TpmPresent = false; info.TpmVersion = "Unavailable"; info.TpmStatus = "Unavailable"; }

        // Defender
        try
        {
            var def = RunPowerShell("Get-MpComputerStatus | Select-Object -ExpandProperty AntivirusEnabled");
            info.DefenderStatus = def.Trim().Equals("True", StringComparison.OrdinalIgnoreCase) ? "Enabled" : "Disabled";
        }
        catch { info.DefenderStatus = "Unavailable"; }

        // Firewall
        try
        {
            var fw = RunPowerShell("(Get-NetFirewallProfile -Profile Domain,Public,Private | Where-Object { $_.Enabled -eq $false } | Measure-Object).Count");
            info.FirewallStatus = fw.Trim() == "0" ? "Enabled" : "Disabled";
        }
        catch { info.FirewallStatus = "Unavailable"; }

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