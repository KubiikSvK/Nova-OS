using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

public interface ISystemInfoService
{
    HostSystemInfo GetHostSystemInfo();
    Task<HostSystemInfo> GetHostSystemInfoAsync();
}