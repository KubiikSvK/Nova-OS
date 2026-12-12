using Microsoft.UI.Xaml.Controls;

namespace NovaOS.Builder.Services;

public interface INavigationService
{
    void SetFrame(Frame frame);
    bool Navigate(Type pageType, object? parameter = null);
    void GoBack();
}

public class NavigationService : INavigationService
{
    private Frame? _frame;

    public void SetFrame(Frame frame)
    {
        _frame = frame;
    }

    public bool Navigate(Type pageType, object? parameter = null)
    {
        if (_frame == null) return false;
        return _frame.Navigate(pageType, parameter);
    }

    public void GoBack()
    {
        if (_frame != null && _frame.CanGoBack)
        {
            _frame.GoBack();
        }
    }
}
