namespace NovaOS.Welcome.Services;

public interface IWelcomeService
{
    Task<bool> IsFirstRunAsync();
    Task MarkCompletedAsync();
    Task<bool> IsNetworkAvailableAsync();
    Task RunDriverDetectionAsync(IProgress<string>? progress = null, CancellationToken ct = default);
    Task RunWindowsUpdateAsync(IProgress<string>? progress = null, CancellationToken ct = default);
    Task ApplyPostInstallTweaksAsync(IProgress<string>? progress = null, CancellationToken ct = default);
    Task<IReadOnlyList<PopularApp>> GetPopularAppsAsync();
    Task InstallAppAsync(PopularApp app, IProgress<double>? progress = null, CancellationToken ct = default);
    Task<bool> RequiresRebootAsync();
    Task ScheduleRebootAsync();
}

public sealed record PopularApp(string Id, string Name, string Description, string DownloadUrl, string? WingetId = null, string Category = "Utilities");
