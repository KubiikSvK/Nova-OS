using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.ControlCenter.Services;
using NovaOS.ControlCenter.ViewModels;

namespace NovaOS.ControlCenter;

public sealed partial class MainPage : Page
{
    public MainViewModel ViewModel { get; }

    public MainPage()
    {
        ViewModel = ViewModelLocator.GetService<MainViewModel>();
        this.InitializeComponent();
    }

    private void NavView_Loaded(object sender, RoutedEventArgs e)
    {
        ViewModel.InitializeNavigation(ContentFrame);
        NavView.SelectedItem = NavView.MenuItems[0];
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            ViewModel.NavigateTo(NavigationRoute.Settings);
        }
        else if (args.SelectedItemContainer is NavigationViewItem item && item.Tag is string tag)
        {
            var route = tag switch
            {
                "dashboard" => NavigationRoute.Dashboard,
                "wizard" => NavigationRoute.BuildWizard,
                _ => NavigationRoute.Dashboard
            };
            ViewModel.NavigateTo(route);
        }
    }
}