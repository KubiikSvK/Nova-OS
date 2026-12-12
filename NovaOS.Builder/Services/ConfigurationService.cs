using System.IO;
using System.Text.Json;
using Microsoft.UI.Xaml;
using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

public class ConfigurationService : IConfigurationService
{
    private readonly string _path;

    public NovaConfiguration Current { get; private set; } = new();

    public ConfigurationService()
    {
        var folder = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        _path = Path.Combine(folder, "nova-config.json");
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(_path)) { Current = new NovaConfiguration(); return; }
            var json = File.ReadAllText(_path);
            var cfg = JsonSerializer.Deserialize(json, NovaConfigurationJsonContext.Default.NovaConfiguration);
            if (cfg is null || cfg.SchemaVersion != 1)
            {
                Current = new NovaConfiguration();
                return;
            }
            Current = cfg;
        }
        catch
        {
            Current = new NovaConfiguration();
        }
    }

    public void Save()
    {
        try
        {
            Current.LastModified = DateTime.UtcNow;
            var json = JsonSerializer.Serialize(Current, NovaConfigurationJsonContext.Default.NovaConfiguration);
            File.WriteAllText(_path, json);
        }
        catch { /* swallow; never crash UI */ }
    }

    public void Reset()
    {
        Current = new NovaConfiguration();
        Save();
    }
}