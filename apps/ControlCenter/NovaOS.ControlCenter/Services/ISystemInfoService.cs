using NovaOS.ControlCenter.Models;

namespace NovaOS.ControlCenter.Services;

public interface ISystemInfoService
{
    HostSystemInfo GetHostSystemInfo();
}