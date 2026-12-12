using Windows.ApplicationModel.Resources;

namespace NovaOS.Builder.Services;

public interface ILocalizationService
{
    string GetString(string key);
}

public class LocalizationService : ILocalizationService
{
    private readonly ResourceLoader _loader;

    public LocalizationService()
    {
        // Use the default resource map; fall back to "Resources" map name.
        try
        {
            _loader = ResourceLoader.GetForViewIndependentUse();
        }
        catch
        {
            _loader = new ResourceLoader("Resources");
        }
    }

    public string GetString(string key)
    {
        try
        {
            var value = _loader.GetString(key);
            return string.IsNullOrEmpty(value) ? key : value;
        }
        catch
        {
            return key;
        }
    }
}