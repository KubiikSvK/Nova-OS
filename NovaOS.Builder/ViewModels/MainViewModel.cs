using CommunityToolkit.Mvvm.ComponentModel;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels;

namespace NovaOS.Builder.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;

    public MainViewModel(INavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    public void InitializeNavigation(Microsoft.UI.Xaml.Controls.Frame frame)
    {
        _navigationService.SetFrame(frame);
    }

    public void NavigateTo(string tag)
    {
        switch (tag)
        {
            case "dashboard":
                _navigationService.Navigate(typeof(Views.DashboardPage));
                break;
            case "source":
                _navigationService.Navigate(typeof(Views.WindowsSourcePage));
                break;
            case "config":
                _navigationService.Navigate(typeof(Views.BuildConfigurationPage));
                break;
            case "build":
                _navigationService.Navigate(typeof(Views.BuildIsoPage));
                break;
            case "settings":
                _navigationService.Navigate(typeof(Views.SettingsPage));
                break;
        }
    }
}
