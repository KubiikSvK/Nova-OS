using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.Builder.ViewModels;

namespace NovaOS.Builder.Views;

public sealed partial class WindowsSourcePage : Page
{
    public WindowsSourceViewModel ViewModel { get; }
    public WindowsDownloadViewModel DownloadViewModel { get; }

    public WindowsSourcePage()
    {
        this.InitializeComponent();
        ViewModel = ViewModelLocator.GetService<WindowsSourceViewModel>();
        DownloadViewModel = ViewModelLocator.GetService<WindowsDownloadViewModel>();
        DataContext = ViewModel;
    }
}