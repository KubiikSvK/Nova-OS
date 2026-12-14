using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace NovaOS.Builder.Converters;

/// <summary>
/// Converts a boolean to an accent violet glow brush (active) or a muted gray brush (inactive).
/// </summary>
public sealed class BoolToAccentVioletGlowConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is bool isActive && isActive)
        {
            // Active: Accent Violet Glow
            return Application.Current.Resources["AccentVioletGlowBrush"] ?? new SolidColorBrush(Microsoft.UI.Colors.MediumPurple);
        }

        // Inactive: Muted gray
        return new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 102, 102, 102));
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotSupportedException();
    }
}