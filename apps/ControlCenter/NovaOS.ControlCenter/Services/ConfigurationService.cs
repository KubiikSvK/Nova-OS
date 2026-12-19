using System.IO;
using System.Text.Json;
using Microsoft.UI.Xaml;
using NovaOS.ControlCenter.Models;

namespace NovaOS.ControlCenter.Services;

public class ConfigurationService : IConfigurationService
{
    private readonly string _path;
    private readonly string _tempPath;

    public NovaConfiguration Current { get; private set; } = new();

    public ConfigurationService()
    {
        var folder = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        _path = Path.Combine(folder, "nova-config.json");
        _tempPath = Path.Combine(folder, "nova-config.json.tmp");
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                Current = new NovaConfiguration();
                return;
            }
            var json = File.ReadAllText(_path);
            var cfg = JsonSerializer.Deserialize(json, NovaConfigurationJsonContext.Default.NovaConfiguration);
            if (cfg is null || cfg.SchemaVersion != 1)
            {
                Current = new NovaConfiguration();
                return;
            }
            if (!Enum.IsDefined(typeof(NovaProfile), cfg.SelectedProfile))
            {
                cfg.SelectedProfile = NovaProfile.Gaming;
            }
            Current = cfg;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ConfigurationService] Load failed: {ex.Message}");
            Current = new NovaConfiguration();
        }
    }

    public void Save()
    {
        try
        {
            Current.LastModified = DateTime.UtcNow;
            var json = JsonSerializer.Serialize(Current, NovaConfigurationJsonContext.Default.NovaConfiguration);
            // Atomic write: write to temp, then replace.
            File.WriteAllText(_tempPath, json);
            if (File.Exists(_path))
            {
                File.Replace(_tempPath, _path, _path + ".bak", ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(_tempPath, _path);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ConfigurationService] Save failed: {ex.Message}");
            try { if (File.Exists(_tempPath)) File.Delete(_tempPath); } catch { }
        }
    }

    public void Reset()
    {
        Current = new NovaConfiguration();
        Save();
    }
}
