using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using NovaOS.ControlCenter.ViewModels;

namespace NovaOS.ControlCenter.Views;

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
        ViewModel.SelectProfileCommand.Execute(NovaOS.ControlCenter.Models.NovaProfile.Gaming);
    }

    private void GamingStreamingCard_Tapped(object sender, TappedRoutedEventArgs e)
    {
        ViewModel.SelectProfileCommand.Execute(NovaOS.ControlCenter.Models.NovaProfile.GamingAndStreaming);
    }

    private void EverydayCard_Tapped(object sender, TappedRoutedEventArgs e)
    {
        ViewModel.SelectProfileCommand.Execute(NovaOS.ControlCenter.Models.NovaProfile.Everyday);
    }
}
