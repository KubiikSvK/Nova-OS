using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels.Wizard;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NovaOS.Builder.ViewModels.Wizard;

/// <summary>
/// State machine for the Build Wizard.
/// Manages wizard steps, navigation, validation, and project state persistence.
/// </summary>
public partial class WizardViewModel : ObservableObject
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IProjectService _projectService;
    private readonly ILocalizationService _localizationService;
    private readonly Dictionary<WizardStep, IWizardStep> _stepInstances = new();
    private readonly SemaphoreSlim _navigationLock = new(1, 1);

    [ObservableProperty]
    private WizardStep _currentStep = WizardStep.WindowsSource;

    [ObservableProperty]
    private int _currentStepIndex = 1;

    [ObservableProperty]
    private int _totalSteps = 5;

    [ObservableProperty]
    private bool _canGoBack = false;

    [ObservableProperty]
    private bool _canGoForward = true;

    [ObservableProperty]
    private bool _isNavigating = false;

    [ObservableProperty]
    private string _navigationButtonText = string.Empty;

    [ObservableProperty]
    private string _stepTitleText = string.Empty;

    [ObservableProperty]
    private double _stepProgress = 20;

    /// <summary>
    /// All wizard steps in order.
    /// </summary>
    public IReadOnlyList<WizardStep> StepOrder { get; } = new[]
    {
        WizardStep.WindowsSource,
        WizardStep.SystemConfiguration,
        WizardStep.BuildIso,
        WizardStep.Completion
    };

    /// <summary>
    /// Step display titles (localized).
    /// </summary>
    public IReadOnlyDictionary<WizardStep, string> StepTitles { get; }

    public WizardViewModel(IServiceProvider serviceProvider, IProjectService projectService, ILocalizationService localizationService)
    {
        _serviceProvider = serviceProvider;
        _projectService = projectService;
        _localizationService = localizationService;

        StepTitles = new Dictionary<WizardStep, string>
        {
            [WizardStep.WindowsSource] = _localizationService.GetString("WizardStepWindowsSource.Text"),
            [WizardStep.SystemConfiguration] = _localizationService.GetString("WizardStepSystemConfig.Text"),
            [WizardStep.BuildIso] = _localizationService.GetString("WizardStepBuildIso.Text"),
            [WizardStep.Completion] = _localizationService.GetString("WizardStepCompletion.Text"),
        };

        InitializeSteps();
        _projectService.CurrentChanged += OnProjectChanged;
        UpdateNavigationState();
    }

    /// <summary>
    /// Initializes all wizard step instances.
    /// </summary>
    private void InitializeSteps()
    {
        _stepInstances[WizardStep.WindowsSource] = _serviceProvider.GetRequiredService<WindowsSourceWizardStep>();
        _stepInstances[WizardStep.SystemConfiguration] = _serviceProvider.GetRequiredService<SystemConfigurationWizardStep>();
        _stepInstances[WizardStep.BuildIso] = _serviceProvider.GetRequiredService<BuildIsoWizardStep>();
        _stepInstances[WizardStep.Completion] = _serviceProvider.GetRequiredService<CompletionWizardStep>();

        foreach (var step in _stepInstances.Values)
        {
            step.CanEnterChanged += OnStepCanEnterChanged;
            step.IsValidChanged += OnStepIsValidChanged;
        }
    }

    /// <summary>
    /// Called when the current project changes.
    /// </summary>
    private void OnProjectChanged(object? sender, EventArgs e)
    {
        // Do not overwrite the wizard's current step on every project change
        // (e.g. when creating a new project) — only InitializeAsync applies the
        // persisted step on explicit load. Keep navigation state in sync.
        if (_projectService.Current != null)
        {
            UpdateNavigationState();
        }
    }

    /// <summary>
    /// Handles CanEnter changes from steps.
    /// </summary>
    private void OnStepCanEnterChanged(object? sender, EventArgs e)
    {
        UpdateNavigationState();
    }

    /// <summary>
    /// Handles IsValid changes from steps.
    /// </summary>
    private void OnStepIsValidChanged(object? sender, EventArgs e)
    {
        UpdateNavigationState();
    }

    /// <summary>
    /// Gets the step instance for a given WizardStep.
    /// </summary>
    public IWizardStep? GetStep(WizardStep step)
    {
        _stepInstances.TryGetValue(step, out var instance);
        return instance;
    }

    /// <summary>
    /// Gets the current step instance.
    /// </summary>
    public IWizardStep? CurrentStepInstance => GetStep(CurrentStep);

    /// <summary>
    /// Navigates to a specific step.
    /// </summary>
    [RelayCommand]
    private async Task NavigateToStepAsync(WizardStep step, CancellationToken cancellationToken = default)
    {
        if (await TryNavigateToStepAsync(step, cancellationToken))
        {
            UpdateNavigationState();
        }
    }

    /// <summary>
    /// Attempts to navigate to a step with validation.
    /// </summary>
    public async Task<bool> TryNavigateToStepAsync(WizardStep targetStep, CancellationToken cancellationToken = default)
    {
        if (!await _navigationLock.WaitAsync(0, cancellationToken))
        {
            return false; // Navigation already in progress
        }

        try
        {
            if (IsNavigating) return false;
            IsNavigating = true;

            var project = _projectService.Current;
            if (project == null) return false;

            var currentStepInstance = CurrentStepInstance;

            // If moving forward, validate current step first
            if ((int)targetStep > (int)CurrentStep)
            {
                if (currentStepInstance != null && !await currentStepInstance.ValidateAsync(project, cancellationToken))
                {
                    return false; // Validation failed
                }
            }

            // Exit current step
            if (currentStepInstance != null)
            {
                await currentStepInstance.OnExitAsync(project, cancellationToken);
            }

            // Check if target step can be entered
            var targetStepInstance = GetStep(targetStep);
            if (targetStepInstance != null && !targetStepInstance.CanEnter)
            {
                return false;
            }

            // Enter target step
            if (targetStepInstance != null)
            {
                await targetStepInstance.OnEnterAsync(project, cancellationToken);
            }

            // Update state
            var previousStep = CurrentStep;
            var previousIndex = CurrentStepIndex;
            CurrentStep = targetStep;
            CurrentStepIndex = Array.IndexOf(StepOrder.ToArray(), targetStep) + 1;
            project.CurrentStep = targetStep;
            var saved = await _projectService.SaveCurrentAsync();
            if (!saved)
            {
                // Revert in-memory state so the wizard does not report a step
                // that was never persisted.
                CurrentStep = previousStep;
                CurrentStepIndex = previousIndex;
                project.CurrentStep = previousStep;
                return false;
            }

            return true;
        }
        finally
        {
            IsNavigating = false;
            _navigationLock.Release();
        }
    }

    /// <summary>
    /// Navigates to the next step.
    /// </summary>
    [RelayCommand]
    private async Task GoNextAsync(CancellationToken cancellationToken = default)
    {
        var currentIndex = Array.IndexOf(StepOrder.ToArray(), CurrentStep);
        if (currentIndex < StepOrder.Count - 1)
        {
            var nextStep = StepOrder[currentIndex + 1];
            await TryNavigateToStepAsync(nextStep, cancellationToken);
        }
        else if (CurrentStep == WizardStep.Completion)
        {
            // Finish wizard
            await FinishWizardAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Navigates to the previous step.
    /// </summary>
    [RelayCommand]
    private async Task GoBackAsync(CancellationToken cancellationToken = default)
    {
        var currentIndex = Array.IndexOf(StepOrder.ToArray(), CurrentStep);
        if (currentIndex > 0)
        {
            var prevStep = StepOrder[currentIndex - 1];
            await TryNavigateToStepAsync(prevStep, cancellationToken);
        }
    }

    /// <summary>
    /// Finishes the wizard and marks the project as configured.
    /// </summary>
    private async Task FinishWizardAsync(CancellationToken cancellationToken = default)
    {
        var project = _projectService.Current;
        if (project != null)
        {
            project.Status = BuildProjectStatus.Configured;
            await _projectService.SaveCurrentAsync();
        }
    }

    /// <summary>
    /// Cancels the wizard and returns to dashboard.
    /// </summary>
    [RelayCommand]
    private void CancelWizard()
    {
        // Navigation handled by the view
    }

    /// <summary>
    /// Updates navigation state (CanGoBack, CanGoForward, button texts, progress).
    /// </summary>
    private void UpdateNavigationState()
    {
        var currentIndex = Array.IndexOf(StepOrder.ToArray(), CurrentStep);

        CanGoBack = currentIndex > 0;
        CanGoForward = CurrentStep != WizardStep.Completion;

        // Update step title
        var stepNumber = currentIndex + 1;
        StepTitleText = string.Format(_localizationService.GetString("WizardStepTitleFormat.Text"), stepNumber, StepOrder.Count);

        // Update progress
        StepProgress = (stepNumber / (double)StepOrder.Count) * 100;

        // Update navigation button text
        if (CurrentStep == WizardStep.Completion)
        {
            NavigationButtonText = _localizationService.GetString("WizardNavFinish.Content");
        }
        else
        {
            NavigationButtonText = _localizationService.GetString("WizardNavNext.Content");
        }

        // Check if current step is valid for forward navigation
        var currentStepInstance = CurrentStepInstance;
        if (currentStepInstance != null && CurrentStep != WizardStep.Completion)
        {
            CanGoForward = currentStepInstance.IsValid;
        }
    }

    /// <summary>
    /// Called when the current step changes (via property changed).
    /// </summary>
    partial void OnCurrentStepChanged(WizardStep value)
    {
        UpdateNavigationState();
        OnPropertyChanged(nameof(IsWindowsSourceActive));
        OnPropertyChanged(nameof(IsSystemConfigurationActive));
        OnPropertyChanged(nameof(IsBuildIsoActive));
        OnPropertyChanged(nameof(IsCompletionActive));
    }

    /// <summary>
    /// Gets whether the Windows Source step is currently active.
    /// </summary>
    public bool IsWindowsSourceActive => CurrentStep == WizardStep.WindowsSource;

    /// <summary>
    /// Gets whether the System Configuration step is currently active.
    /// </summary>
    public bool IsSystemConfigurationActive => CurrentStep == WizardStep.SystemConfiguration;

    /// <summary>
    /// Gets whether the Build ISO step is currently active.
    /// </summary>
    public bool IsBuildIsoActive => CurrentStep == WizardStep.BuildIso;

    /// <summary>
    /// Gets whether the Completion step is currently active.
    /// </summary>
    public bool IsCompletionActive => CurrentStep == WizardStep.Completion;

    /// <summary>
    /// Initializes the wizard with the current project.
    /// </summary>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var project = _projectService.Current;
        if (project != null)
        {
            CurrentStep = project.CurrentStep;
            var stepInstance = CurrentStepInstance;
            if (stepInstance != null)
            {
                await stepInstance.OnEnterAsync(project, cancellationToken);
            }
        }
    }

    /// <summary>
    /// Resets all steps to initial state.
    /// </summary>
    public void Reset()
    {
        foreach (var step in _stepInstances.Values)
        {
            step.Reset();
        }
        CurrentStep = WizardStep.WindowsSource;
        CurrentStepIndex = 1;
        UpdateNavigationState();
    }
}