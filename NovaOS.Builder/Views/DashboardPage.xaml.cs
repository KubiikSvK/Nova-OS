using Microsoft.UI.Xaml.Controls;
using NovaOS.Builder.ViewModels;

namespace NovaOS.Builder.Views;

public sealed partial class DashboardPage : Page
{
    public DashboardViewModel ViewModel { get; }

    public DashboardPage()
    {
        ViewModel = ViewModelLocator.GetService<DashboardViewModel>();
        this.InitializeComponent();
    }
}
