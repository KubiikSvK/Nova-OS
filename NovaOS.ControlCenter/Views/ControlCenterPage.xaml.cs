using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.ControlCenter.Services;
using NovaOS.ControlCenter.ViewModels.ControlCenter;

namespace NovaOS.ControlCenter.Views;

public sealed partial class ControlCenterPage : Page
{
    public ControlCenterViewModel ViewModel { get; }

    public ControlCenterPage()
    {
        this.InitializeComponent();
        ViewModel = ViewModelLocator.GetService<ControlCenterViewModel>();
        DataContext = ViewModel;
        Loaded += async (s, e) =>
        {
            await ViewModel.RefreshAsync();
            await ViewModel.LoadStartupItemsAsync();
            await ViewModel.CheckTweakDriftAsync();
            await ViewModel.DetectBloatwareAsync();
        };
    }
}
EOF
echo done