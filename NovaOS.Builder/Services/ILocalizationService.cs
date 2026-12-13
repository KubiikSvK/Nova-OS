using Windows.ApplicationModel.Resources;

namespace NovaOS.Builder.Services;

public interface ILocalizationService
{
    string GetString(string key);
}

public class LocalizationService : ILocalizationService
{
    // GetForCurrentView resolves qualified resource keys (e.g. "WizardNavNext.Content")
    // against the active language. GetForViewIndependentUse returns empty strings for
    // these qualified keys, which caused literal keys to be displayed.
    // Lazy-initialized because the service is constructed before the window exists.
    private ResourceLoader? _loader;

    private ResourceLoader Loader
    {
        get
        {
            if (_loader == null)
            {
                _loader = ResourceLoader.GetForCurrentView("Resources");
            }
            return _loader;
        }
    }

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
