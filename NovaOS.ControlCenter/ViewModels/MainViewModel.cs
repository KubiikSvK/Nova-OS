using CommunityToolkit.Mvvm.ComponentModel;
using NovaOS.ControlCenter.Services;

namespace NovaOS.ControlCenter.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IProjectService _projectService;

    public MainViewModel(INavigationService navigationService, IProjectService projectService)
    {
        _navigationService = navigationService;
        _projectService = projectService;
    }

    public void InitializeNavigation(Microsoft.UI.Xaml.Controls.Frame frame)
    {
        _navigationService.SetFrame(frame);
    }

    public void NavigateTo(NavigationRoute route, NavigationParameters? parameters = null)
    {
        switch (route)
        {
            case NavigationRoute.Dashboard:
                _navigationService.Navigate(NavigationRoute.Dashboard);
                break;

            case NavigationRoute.BuildWizard:
                // For BuildWizard, we need to either create a new project or resume existing
                // If no parameters with ProjectId, create new project
                if (parameters?.Has(NavigationParameters.ProjectIdKey) != true)
                {
                    _projectService.CreateProject();
                }
                _navigationService.Navigate(NavigationRoute.BuildWizard, parameters);
                break;

            case NavigationRoute.Settings:
                _navigationService.Navigate(NavigationRoute.Settings);
                break;
        }
    }
}