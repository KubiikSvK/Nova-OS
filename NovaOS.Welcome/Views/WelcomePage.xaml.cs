using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.Welcome.Services;
using NovaOS.Welcome.ViewModels.Welcome;

namespace NovaOS.Welcome.Views;

public sealed partial class WelcomePage : Page
{
    public WelcomeViewModel ViewModel { get; }
    public WelcomePage()
    {
        this.InitializeComponent();
        ViewModel = ViewModelLocator.GetService<WelcomeViewModel>();
        DataContext = ViewModel;
    }
    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var app in ViewModel.AvailableApps)
            if (!ViewModel.SelectedApps.Contains(app)) ViewModel.SelectedApps.Add(app);
    }
    private void SelectNone_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SelectedApps.Clear();
    }
}
