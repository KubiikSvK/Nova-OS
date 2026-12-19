using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using NovaOS.Welcome.ViewModels;

namespace NovaOS.Welcome.Views;

public sealed partial class BuildConfigurationPage : Page
{
    public BuildConfigurationViewModel ViewModel { get; }

    public BuildConfigurationPage()
    {
        ViewModel = ViewModelLocator.GetService<BuildConfigurationViewModel>();
        DataContext = ViewModel;
        this.InitializeComponent();
    }

    private void GamingCard_Tapped(object sender, TappedRoutedEventArgs e)
    {
        ViewModel.SelectProfileCommand.Execute(NovaOS.Welcome.Models.NovaProfile.Gaming);
    }

    private void GamingStreamingCard_Tapped(object sender, TappedRoutedEventArgs e)
    {
        ViewModel.SelectProfileCommand.Execute(NovaOS.Welcome.Models.NovaProfile.GamingAndStreaming);
    }

    private void EverydayCard_Tapped(object sender, TappedRoutedEventArgs e)
    {
        ViewModel.SelectProfileCommand.Execute(NovaOS.Welcome.Models.NovaProfile.Everyday);
    }
}
