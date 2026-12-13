using Microsoft.Windows.ApplicationModel.Resources;

namespace NovaOS.ControlCenter.Services;

public interface ILocalizationService
{
    string GetString(string key);
}

public class LocalizationService : ILocalizationService
{
    private static readonly ResourceManager _resourceManager = new();

    public string GetString(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        var normalizedKey = key.Contains('.') && !key.Contains('/')
            ? key.Replace('.', '/')
            : key;

        try
        {
            var context = _resourceManager.CreateResourceContext();
            var candidate = _resourceManager.MainResourceMap.GetValue($"Files/{normalizedKey}", context);
            if (candidate != null && !string.IsNullOrEmpty(candidate.ValueAsString))
            {
                return candidate.ValueAsString;
            }

            candidate = _resourceManager.MainResourceMap.GetValue(normalizedKey, context);
            if (candidate != null && !string.IsNullOrEmpty(candidate.ValueAsString))
            {
                return candidate.ValueAsString;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LocalizationService] Error resolving key '{key}': {ex.Message}");
        }

        return key;
    }
}
