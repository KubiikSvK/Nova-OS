namespace NovaOS.ControlCenter.Services;

public interface ISystemMonitorService
{
    Task<SystemHealthSnapshot> GetSnapshotAsync(CancellationToken ct = default);
    Task<IReadOnlyList<StartupItem>> GetStartupItemsAsync(CancellationToken ct = default);
    Task DisableStartupItemAsync(StartupItem item, CancellationToken ct = default);
    Task<IReadOnlyList<TweakDrift>> CheckTweakDriftAsync(CancellationToken ct = default);
    Task RepairTweakDriftAsync(TweakDrift drift, CancellationToken ct = default);
    Task<IReadOnlyList<BloatwareItem>> DetectBloatwareAsync(CancellationToken ct = default);
    Task RemoveBloatwareAsync(BloatwareItem item, CancellationToken ct = default);
}

public sealed record SystemHealthSnapshot(
    double CpuUsagePercent,
    double CpuTempCelsius,
    double RamUsedGb,
    double RamTotalGb,
    double GpuUsagePercent,
    double VramUsedGb,
    double VramTotalGb,
    double DiskUsedGb,
    double DiskTotalGb,
    string CpuName,
    string GpuName,
    string HealthGrade,
    IReadOnlyList<string> Recommendations);

public sealed record StartupItem(string Name, string Command, string Location, bool IsEnabled, string Impact);

public sealed record TweakDrift(string TweakId, string Name, string Expected, string Actual, bool IsDrifted);

public sealed record BloatwareItem(string PackageName, string DisplayName, string Reason, bool IsRemovable);