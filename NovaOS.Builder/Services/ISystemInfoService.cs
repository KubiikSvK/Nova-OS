using NovaOS.Builder.Models;
using System.Threading.Tasks;

namespace NovaOS.Builder.Services;

public interface ISystemInfoService
{
    HostSystemInfo GetHostSystemInfo();
    Task<HostSystemInfo> GetHostSystemInfoAsync();
    void RefreshCache();
    Task RefreshCacheAsync();
}