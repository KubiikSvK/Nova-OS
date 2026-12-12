using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.Builder.ViewModels;
using NovaOS.Builder;

namespace NovaOS.Builder.Views;

public sealed partial class WindowsSourcePage : Page
{
    public WindowsSourceViewModel ViewModel { get; }

    public WindowsSourcePage()
    {
        this.InitializeComponent();
        ViewModel = ViewModelLocator.GetService<WindowsSourceViewModel>();
        DataContext = ViewModel;
    }
}
