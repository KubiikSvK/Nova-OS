using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels;

namespace NovaOS.Builder.Views;

public sealed partial class BuildWizardPage : Page
{
    private readonly IProjectService _projectService;
    private readonly ILocalizationService _localizationService;
    private WizardStep _currentStep = WizardStep.WindowsSource;
    private NavigationParameters? _navigationParameters;

    public BuildWizardPage()
    {
        _projectService = ViewModelLocator.GetService<IProjectService>();
        _localizationService = ViewModelLocator.GetService<ILocalizationService>();
        this.InitializeComponent();
        _projectService.CurrentChanged += ProjectService_CurrentChanged;
        this.Unloaded += BuildWizardPage_Unloaded;
    }

    private void ProjectService_CurrentChanged(object? sender, EventArgs e)
    {
        // Navigation parameter takes precedence over project state
        if (_navigationParameters is { } parameters && parameters.Has(NavigationParameters.WizardStepKey))
        {
            var requestedStep = parameters.Get<WizardStep>(NavigationParameters.WizardStepKey);
            if (requestedStep != default)
            {
                _currentStep = requestedStep;
                return;
            }
        }
        var project = _projectService.Current;
        if (project is not null)
        {
            _currentStep = project.CurrentStep;
        }
    }

    private void BuildWizardPage_Unloaded(object sender, RoutedEventArgs e)
    {
        _projectService.CurrentChanged -= ProjectService_CurrentChanged;
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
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
                _currentStep = requestedStep;
            }
        }
        else
        {
            var project = _projectService.Current;
            if (project is not null)
            {
                _currentStep = project.CurrentStep;
            }
        }

        ShowStep(_currentStep);
    }

    private void BindProject()
    {
        var project = _projectService.Current;
        if (project is not null && (_navigationParameters is null || !_navigationParameters.Has(NavigationParameters.WizardStepKey)))
        {
            _currentStep = project.CurrentStep;
        }
    }

    public void ShowStep(WizardStep step)
    {
        _currentStep = step;
        if (_projectService.Current != null)
        {
            _projectService.Current.CurrentStep = step;
        }
        UpdateStepIndicator(step);

        Type? pageType = step switch
        {
            WizardStep.WindowsSource => typeof(WindowsSourcePage),
            WizardStep.SystemConfiguration => typeof(BuildConfigurationPage),
            WizardStep.BuildIso => typeof(BuildIsoPage),
            WizardStep.Completion => typeof(WizardCompletionPage),
            _ => typeof(WindowsSourcePage)
        };

        WizardFrame.Navigate(pageType);

        BackButton.IsEnabled = step != WizardStep.WindowsSource;

        // Update Next/Finish button text
        if (step == WizardStep.Completion)
        {
            NextButton.Content = _localizationService.GetString("WizardNavFinish.Content");
        }
        else
        {
            NextButton.Content = _localizationService.GetString("WizardNavNext.Content");
        }
    }

    private void UpdateStepIndicator(WizardStep step)
    {
        var stepNum = (int)step;
        var format = _localizationService.GetString("WizardStepTitleFormat.Text");
        StepTitleText.Text = string.Format(format, stepNum);
        StepProgress.Value = stepNum * 25;

        SetStepLabelColor(Step01Label, step == WizardStep.WindowsSource);
        SetStepLabelColor(Step02Label, step == WizardStep.SystemConfiguration);
        SetStepLabelColor(Step03Label, step == WizardStep.BuildIso);
        SetStepLabelColor(Step04Label, step == WizardStep.Completion);
    }

    private static void SetStepLabelColor(TextBlock label, bool active)
    {
        label.Foreground = active
            ? new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.MediumPurple)
            : new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 102, 102, 102));
    }

    private async void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentStep > WizardStep.WindowsSource)
        {
            ShowStep((WizardStep)((int)_currentStep - 1));
            await _projectService.SaveCurrentAsync();
        }
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        // Validate current step before allowing navigation forward
        if (!await ValidateCurrentStepAsync())
        {
            return;
        }

        if (_currentStep < WizardStep.Completion)
        {
            ShowStep((WizardStep)((int)_currentStep + 1));
        }
        else
        {
            // Finish wizard - mark project as configured and return to dashboard
            if (_projectService.Current != null)
            {
                _projectService.Current.Status = BuildProjectStatus.Configured;
                await _projectService.SaveCurrentAsync();
            }
            Frame?.Navigate(typeof(DashboardPage));
        }
        await _projectService.SaveCurrentAsync();
    }

    private async Task<bool> ValidateCurrentStepAsync()
    {
        var project = _projectService.Current;
        if (project == null) return false;

        switch (_currentStep)
        {
            case WizardStep.WindowsSource:
                // Must have Windows source selected and verified
                if (string.IsNullOrWhiteSpace(project.Source.IsoPath))
                {
                    await ShowValidationErrorAsync("ValidationNoSource.Title", "ValidationNoSource.Message");
                    return false;
                }
                // Block forward navigation if inspection failed (no editions found)
                if (string.IsNullOrWhiteSpace(project.Source.Sha256))
                {
                    await ShowValidationErrorAsync("ValidationNoSource.Title", "ValidationNoSource.Message");
                    return false;
                }
                break;

            case WizardStep.SystemConfiguration:
                // Must have a configuration profile selected
                if (project.Configuration?.SelectedProfile == NovaProfile.NotSelected)
                {
                    await ShowValidationErrorAsync("ValidationNoConfig.Title", "ValidationNoConfig.Message");
                    return false;
                }
                break;

            case WizardStep.BuildIso:
                // Must have output settings configured
                if (string.IsNullOrWhiteSpace(project.Output.OutputDirectory))
                {
                    await ShowValidationErrorAsync("ValidationNoOutput.Title", "ValidationNoOutput.Message");
                    return false;
                }
                break;

            case WizardStep.Completion:
                // No validation needed on completion step
                break;
        }

        return true;
    }

    private async Task ShowValidationErrorAsync(string titleKey, string messageKey)
    {
        var title = _localizationService.GetString(titleKey);
        var message = _localizationService.GetString(messageKey);

        // Use ContentDialog for validation errors
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = _localizationService.GetString("WizardNavCancel.Content"),
            XamlRoot = this.XamlRoot
        };
        await dialog.ShowAsync();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Frame?.Navigate(typeof(DashboardPage));
    }
}