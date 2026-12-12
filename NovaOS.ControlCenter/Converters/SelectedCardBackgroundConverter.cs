using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace NovaOS.ControlCenter.Converters;

public sealed class SelectedCardBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is true)
            return Application.Current.Resources["CosmicPurpleDarkBrush"];
        return Application.Current.Resources["GraphiteCardBrush"];
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}
