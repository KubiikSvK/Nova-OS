using Microsoft.UI.Xaml.Controls;
using Windows.Storage;

namespace NovaOS.ControlCenter.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        Loaded += SettingsPage_Loaded;
    }

    private void SettingsPage_Loaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        try
        {
            var saved = ApplicationData.Current.LocalSettings.Values["AppLanguage"] as string ?? "en-US";
            foreach (ComboBoxItem item in LanguageComboBox.Items)
            {
                if (item.Tag as string == saved)
                {
                    LanguageComboBox.SelectedItem = item;
                    break;
                }
            }
        }
        catch { }
    }

    private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LanguageComboBox.SelectedItem is ComboBoxItem item)
        {
            var lang = item.Tag as string;
            if (!string.IsNullOrWhiteSpace(lang))
            {
                try
                {
                    ApplicationData.Current.LocalSettings.Values["AppLanguage"] = lang;
                    Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = lang;
                }
                catch { }
            }
        }
    }
}
