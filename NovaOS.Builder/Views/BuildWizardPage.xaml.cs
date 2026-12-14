using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels;
using NovaOS.Builder.ViewModels.Wizard;

namespace NovaOS.Builder.Views;

public sealed partial class BuildWizardPage : Page
{
    private readonly IProjectService _projectService;
    private readonly ILocalizationService _localizationService;
    private readonly WizardViewModel _wizardViewModel;
    private NavigationParameters? _navigationParameters;

    public WizardViewModel ViewModel => _wizardViewModel;

    public BuildWizardPage()
    {
        _projectService = ViewModelLocator.GetService<IProjectService>();
        _localizationService = ViewModelLocator.GetService<ILocalizationService>();
        _wizardViewModel = ViewModelLocator.GetService<WizardViewModel>();

        this.InitializeComponent();
        this.DataContext = _wizardViewModel;

        _projectService.CurrentChanged += ProjectService_CurrentChanged;
        this.Unloaded += BuildWizardPage_Unloaded;
    }

    private void ProjectService_CurrentChanged(object? sender, EventArgs e)
    {
        // The WizardViewModel handles project changes internally
    }

    private void BuildWizardPage_Unloaded(object sender, RoutedEventArgs e)
    {
        _projectService.CurrentChanged -= ProjectService_CurrentChanged;
    }

    protected override async void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        // Capture navigation parameters
        _navigationParameters = NavigationParameters.FromObject(e.Parameter);
        this.SetNavigationParameters(_navigationParameters);

        // Deep link to specific step takes precedence
        if (_navigationParameters is { } parameters && parameters.Has(NavigationParameters.WizardStepKey))
        {
            var requestedStep = parameters.Get<WizardStep>(NavigationParameters.WizardStepKey);
            if (requestedStep != default)
            {
                await _wizardViewModel.TryNavigateToStepAsync(requestedStep);
                return;
            }
        }

        // Initialize wizard with current project
        await _wizardViewModel.InitializeAsync();
    }

    private void UpdateStepIndicator()
    {
        // The step indicator is now bound to WizardViewModel properties
    }

    private async void BackButton_Click(object sender, RoutedEventArgs e)
    {
        await _wizardViewModel.GoBackAsync();
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        await _wizardViewModel.GoNextAsync();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Frame?.Navigate(typeof(DashboardPage));
    }
}