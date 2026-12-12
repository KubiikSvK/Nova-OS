using Windows.ApplicationModel.Resources;

namespace NovaOS.ControlCenter.Services;

public interface ILocalizationService
{
    string GetString(string key);
}

public class LocalizationService : ILocalizationService
{
    private readonly ResourceLoader _loader = ResourceLoader.GetForViewIndependentUse();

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