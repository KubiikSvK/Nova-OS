using NovaOS.Welcome.Models;

namespace NovaOS.Welcome.Services;

public interface IConfigurationService
{
    NovaConfiguration Current { get; }
    void Load();
    void Save();
    void Reset();
}