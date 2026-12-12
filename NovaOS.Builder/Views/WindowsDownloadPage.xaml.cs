using Microsoft.UI.Xaml.Controls;
using NovaOS.Builder.ViewModels;

namespace NovaOS.Builder.Views;

public sealed partial class WindowsDownloadPage : Page
{
    public WindowsDownloadViewModel ViewModel { get; }

    public WindowsDownloadPage(WindowsDownloadViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }
}