using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

public interface IConfigurationService
{
    NovaConfiguration Current { get; }
    void Load();
    void Save();
    void Reset();
}