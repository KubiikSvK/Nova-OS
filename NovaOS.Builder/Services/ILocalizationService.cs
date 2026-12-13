using Microsoft.Windows.ApplicationModel.Resources;
using System;

namespace NovaOS.Builder.Services;

public interface ILocalizationService
{
    string GetString(string key);
}

public class LocalizationService : ILocalizationService
{
    // ResourceManager is the modern WinAppSDK API for view-independent resource access.
    private static readonly ResourceManager _resourceManager = new();

    // Subtree cache to avoid re-opening the subtree on every lookup.
    private static readonly ResourceMap _resourceMap = _resourceManager.MainResourceMap.GetSubtree("Resources");

    public string GetString(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        // Normalize dot-separated resource keys to slash-separated paths (e.g. "WizardNavNext.Content" -> "WizardNavNext/Content")
        var normalizedKey = key.Contains('.') && !key.Contains('/')
            ? key.Replace('.', '/')
            : key;

        try
        {
            var context = _resourceManager.CreateResourceContext();
            var candidate = _resourceMap.GetValue(normalizedKey, context);

            if (candidate != null && !string.IsNullOrEmpty(candidate.ValueAsString))
            {
                return candidate.ValueAsString;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LocalizationService] Error resolving key '{key}' (normalized: '{normalizedKey}'): {ex.Message}");
        }

        // Return key if no translation found (existing fallback behavior)
        return key;
    }
}
