namespace NovaOS.ControlCenter.Models;

public class HostSystemInfo
{
    public string OsEdition { get; set; } = "Unknown";
    public string OsVersion { get; set; } = "Unknown";
    public string OsBuild { get; set; } = "Unknown";
    public string Architecture { get; set; } = "Unknown";
    public string ActivationStatus { get; set; } = "Unknown";
    public string CpuModel { get; set; } = "Unknown";
    public int PhysicalCores { get; set; } = 0;
    public int LogicalProcessors { get; set; } = 0;
    public double CpuUsagePercent { get; set; } = 0;
    public List<string> GpuModels { get; set; } = new();
    public List<long> GpuVramBytes { get; set; } = new();
    public long TotalRamBytes { get; set; } = 0;
    public long UsedRamBytes { get; set; } = 0;
    public long AvailableRamBytes { get; set; } = 0;
    public double RamUsagePercent { get; set; } = 0;
    public List<DriveInfoModel> Drives { get; set; } = new();
    public string MotherboardManufacturer { get; set; } = "Unknown";
    public string MotherboardModel { get; set; } = "Unknown";
    public string BiosManufacturer { get; set; } = "Unknown";
    public string BiosVersion { get; set; } = "Unknown";
    public string FirmwareMode { get; set; } = "Unknown";
    public bool SecureBootEnabled { get; set; } = false;
    public bool TpmPresent { get; set; } = false;
    public string TpmVersion { get; set; } = "Unknown";
    public string TpmStatus { get; set; } = "Unknown";
    public string DefenderStatus { get; set; } = "Unknown";
    public string FirewallStatus { get; set; } = "Unknown";
}

public class DriveInfoModel
{
    public string Name { get; set; } = string.Empty;
    public string Model { get; set; } = "Unknown";
    public long TotalBytes { get; set; } = 0;
    public long FreeBytes { get; set; } = 0;
    public double UsagePercent => TotalBytes > 0 ? (1.0 - (double)FreeBytes / TotalBytes) * 100.0 : 0;
}