using NovaOS.Welcome.Models;

namespace NovaOS.Welcome.Services;

public interface ISystemInfoService
{
    HostSystemInfo GetHostSystemInfo();
}