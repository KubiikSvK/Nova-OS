using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.Builder.ViewModels;

namespace NovaOS.Builder.Views;

public sealed partial class WindowsDownloadPage : Page
{
    public WindowsDownloadViewModel ViewModel { get; }

    public WindowsDownloadPage()
    {
        ViewModel = ViewModelLocator.GetService<WindowsDownloadViewModel>();
        InitializeComponent();
    }

    private void BackToSourceSelection_Click(object sender, RoutedEventArgs e)
    {
        Frame?.Navigate(typeof(WindowsSourcePage));
    }
}