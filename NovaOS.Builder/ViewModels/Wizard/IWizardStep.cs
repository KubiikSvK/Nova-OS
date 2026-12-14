using CommunityToolkit.Mvvm.ComponentModel;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using System.Threading;
using System.Threading.Tasks;

namespace NovaOS.Builder.ViewModels.Wizard;

/// <summary>
/// Interface for a wizard step in the state machine.
/// Each step is responsible for its own validation, data persistence, and UI state.
/// </summary>
public interface IWizardStep : INotifyPropertyChanged
{
    /// <summary>
    /// Unique identifier for this wizard step.
    /// </summary>
    WizardStep StepId { get; }

    /// <summary>
    /// Localized display title for the step indicator.
    /// </summary>
    string DisplayTitle { get; }

    /// <summary>
    /// Whether this step can be navigated to (prerequisites met).
    /// </summary>
    bool CanEnter { get; }

    /// <summary>
    /// Whether the step's data is valid and allows forward navigation.
    /// </summary>
    bool IsValid { get; }

    /// <summary>
    /// Validation error message if the step is invalid.
    /// </summary>
    string? ValidationError { get; }

    /// <summary>
    /// Called when the step becomes active.
    /// Load data, restore from project, etc.
    /// </summary>
    /// <param name="project">The current build project.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task OnEnterAsync(BuildProject project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Called when leaving this step (going forward or backward).
    /// Persist data to project, cleanup, etc.
    /// </summary>
    /// <param name="project">The current build project.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task OnExitAsync(BuildProject project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates the step's current state.
    /// Called before allowing forward navigation.
    /// </summary>
    /// <param name="project">The current build project.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if valid, false otherwise. Sets ValidationError if invalid.</returns>
    Task<bool> ValidateAsync(BuildProject project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets the step to its initial state.
    /// </summary>
    void Reset();

    /// <summary>
    /// Event raised when CanEnter changes.
    /// </summary>
    event EventHandler? CanEnterChanged;

    /// <summary>
    /// Event raised when IsValid changes.
    /// </summary>
    event EventHandler? IsValidChanged;
}