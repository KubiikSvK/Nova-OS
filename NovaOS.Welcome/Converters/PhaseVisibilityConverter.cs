using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using NovaOS.Welcome.ViewModels.Welcome;
using System;

namespace NovaOS.Welcome.Converters;

public class PhaseVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is WelcomePhase phase && parameter is string target && Enum.TryParse<WelcomePhase>(target, out var t))
            return phase == t ? Visibility.Visible : Visibility.Collapsed;
        return Visibility.Collapsed;
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}
