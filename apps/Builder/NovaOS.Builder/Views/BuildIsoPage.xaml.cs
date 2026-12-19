using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.Builder.ViewModels;

namespace NovaOS.Builder.Views;

public sealed partial class BuildIsoPage : Page
{
    public BuildIsoViewModel ViewModel { get; }

    public BuildIsoPage()
    {
        ViewModel = ViewModelLocator.GetService<BuildIsoViewModel>();
        DataContext = ViewModel;
        this.InitializeComponent();
    }

    private async void BrowseOutput_Click(object sender, RoutedEventArgs e)
        => await ViewModel.BrowseOutputCommand.ExecuteAsync(null);

    private async void Build_Click(object sender, RoutedEventArgs e)
        => await ViewModel.BuildCommand.ExecuteAsync(null);
}