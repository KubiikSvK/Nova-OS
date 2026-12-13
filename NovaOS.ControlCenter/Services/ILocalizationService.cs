using Windows.ApplicationModel.Resources;

namespace NovaOS.ControlCenter.Services;

public interface ILocalizationService
{
    string GetString(string key);
}

public class LocalizationService : ILocalizationService
{
    private ResourceLoader? _loader;
    private ResourceLoader Loader => _loader ??= ResourceLoader.GetForCurrentView("Resources");

    public string GetString(string key)
    {
        try
        {
            var value = Loader.GetString(key);
            return string.IsNullOrEmpty(value) ? key : value;
        }
        catch
        {
            return key;
        }
    }
}
