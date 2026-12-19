using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.ControlCenter.Models;
using NovaOS.ControlCenter.Services;

namespace NovaOS.ControlCenter.Views;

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
        _projectService.CurrentChanged += (_, _) => BindProject();
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        // Capture navigation parameters
        _navigationParameters = NavigationParameters.FromObject(e.Parameter);
        this.SetNavigationParameters(_navigationParameters);

        // Check for deep link to specific step
        if (_navigationParameters is { } parameters && parameters.Has(NavigationParameters.WizardStepKey))
        {
            var requestedStep = parameters.Get<WizardStep>(NavigationParameters.WizardStepKey);
            if (requestedStep != default)
            {
                _currentStep = requestedStep;
            }
        }

        BindProject();
        ShowStep(_currentStep);
    }

    private void BindProject()
    {
        var project = _projectService.Current;
        if (project is not null)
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
        if (!ValidateCurrentStep())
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

    private bool ValidateCurrentStep()
    {
        var project = _projectService.Current;
        if (project == null) return false;

        switch (_currentStep)
        {
            case WizardStep.WindowsSource:
                // Must have Windows source selected
                if (string.IsNullOrWhiteSpace(project.Source.IsoPath))
                {
                    ShowValidationError("ValidationNoSource.Title", "ValidationNoSource.Message");
                    return false;
                }
                break;

            case WizardStep.SystemConfiguration:
                // Must have a configuration profile selected
                if (project.Configuration?.SelectedProfile == NovaProfile.NotSelected)
                {
                    ShowValidationError("ValidationNoConfig.Title", "ValidationNoConfig.Message");
                    return false;
                }
                break;

            case WizardStep.BuildIso:
                // Must have output settings configured
                if (string.IsNullOrWhiteSpace(project.Output.OutputDirectory))
                {
                    ShowValidationError("ValidationNoOutput.Title", "ValidationNoOutput.Message");
                    return false;
                }
                break;

            case WizardStep.Completion:
                // No validation needed on completion step
                break;
        }

        return true;
    }

    private void ShowValidationError(string titleKey, string messageKey)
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
        _ = dialog.ShowAsync();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Frame?.Navigate(typeof(DashboardPage));
    }
}