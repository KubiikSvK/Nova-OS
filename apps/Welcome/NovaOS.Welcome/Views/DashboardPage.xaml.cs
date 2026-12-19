using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.Welcome.Services;
using NovaOS.Welcome.ViewModels;

namespace NovaOS.Welcome.Views;

public sealed partial class DashboardPage : Page
{
    public DashboardViewModel ViewModel { get; }
    private readonly INavigationService _navigationService;

    public DashboardPage()
    {
        this.InitializeComponent();
        ViewModel = ViewModelLocator.GetService<DashboardViewModel>();
        _navigationService = ViewModelLocator.GetService<INavigationService>();
        DataContext = ViewModel;
    }

    private void StartConfiguration_Click(object sender, RoutedEventArgs e)
    {
        // Navigate to BuildWizard using typed route - creates new project
        _navigationService.Navigate(NavigationRoute.BuildWizard);
    }

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        _navigationService.Navigate(NavigationRoute.Settings);
    }
}