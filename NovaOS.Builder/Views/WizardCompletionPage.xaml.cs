using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;

namespace NovaOS.Builder.Views;

public sealed partial class WizardCompletionPage : Page
{
    private readonly IProjectService _projectService;
    private readonly INavigationService _navigationService;

    public WizardCompletionPage()
    {
        _projectService = ViewModelLocator.GetService<IProjectService>();
        _navigationService = ViewModelLocator.GetService<INavigationService>();
        this.InitializeComponent();
        Loaded += WizardCompletionPage_Loaded;
    }

    private void WizardCompletionPage_Loaded(object sender, RoutedEventArgs e)
    {
        var project = _projectService.Current;
        if (project is null) return;

        ProjectNameText.Text = project.Name;
        SourceText.Text = string.IsNullOrEmpty(project.Source.IsoPath) ? "Not specified" : project.Source.IsoPath;
        EditionArchText.Text = $"{project.Source.Edition} / {project.Source.Architecture}".Trim(' ', '/');
        ProfileText.Text = project.Configuration.SelectedProfile.ToString();
        IntegrityText.Text = project.Source.ChecksumCalculated ? "Checksum calculated" : "Checksum not calculated";
        var lastBuild = project.History.LastOrDefault();
        OutputText.Text = lastBuild != null && !string.IsNullOrEmpty(lastBuild.OutputPath)
            ? $"{lastBuild.OutputPath} ({lastBuild.FileSizeBytes} bytes, SHA-256: {lastBuild.Sha256})"
            : (string.IsNullOrEmpty(project.Output.OutputDirectory) ? "Not specified" : project.Output.OutputDirectory);
        ReadinessText.Text = project.Status == BuildProjectStatus.BuildCompleted
            ? "Build completed successfully"
            : project.Status == BuildProjectStatus.Configured ? "Ready for build" : project.Status.ToString();
    }

    private void EditConfig_Click(object sender, RoutedEventArgs e)
    {
        // Navigate back to System Configuration step (step 2) via parent BuildWizardPage frame
        if (Frame?.Content is BuildWizardPage wizard)
        {
            wizard.ShowStep(WizardStep.SystemConfiguration);
        }
        else
        {
            var navParams = new NavigationParameters();
            navParams.Set(NavigationParameters.WizardStepKey, WizardStep.SystemConfiguration);
            _navigationService.Navigate(NavigationRoute.BuildWizard, navParams);
        }
    }

    private void NewProject_Click(object sender, RoutedEventArgs e)
    {
        _projectService.CreateProject();
        _navigationService.Navigate(NavigationRoute.BuildWizard);
    }

    private void ReturnDashboard_Click(object sender, RoutedEventArgs e)
    {
        _ = _projectService.SaveCurrentAsync();
        _navigationService.Navigate(NavigationRoute.Dashboard);
    }
}