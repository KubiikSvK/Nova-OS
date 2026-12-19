using NovaOS.ControlCenter.Models;

namespace NovaOS.ControlCenter.Services;

public interface IConfigurationService
{
    NovaConfiguration Current { get; }
    void Load();
    void Save();
    void Reset();
}