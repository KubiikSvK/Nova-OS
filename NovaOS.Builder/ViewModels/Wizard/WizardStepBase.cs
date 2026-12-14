using CommunityToolkit.Mvvm.ComponentModel;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace NovaOS.Builder.ViewModels.Wizard;

/// <summary>
/// Base class for wizard steps providing common functionality.
/// </summary>
public abstract class WizardStepBase : ObservableObject, IWizardStep
{
    private bool _canEnter = true;
    private bool _isValid = false;
    private string? _validationError;

    /// <summary>
    /// Unique identifier for this wizard step.
    /// </summary>
    public abstract WizardStep StepId { get; }

    /// <summary>
    /// Localized display title for the step indicator.
    /// </summary>
    public abstract string DisplayTitle { get; }

    /// <summary>
    /// Whether this step can be navigated to (prerequisites met).
    /// </summary>
    public bool CanEnter
    {
        get => _canEnter;
        protected set => SetProperty(ref _canEnter, value, onChanged: () => CanEnterChanged?.Invoke(this, EventArgs.Empty));
    }

    /// <summary>
    /// Whether the step's data is valid and allows forward navigation.
    /// </summary>
    public bool IsValid
    {
        get => _isValid;
        protected set => SetProperty(ref _isValid, value, onChanged: () => IsValidChanged?.Invoke(this, EventArgs.Empty));
    }

    /// <summary>
    /// Validation error message if the step is invalid.
    /// </summary>
    public string? ValidationError
    {
        get => _validationError;
        protected set => SetProperty(ref _validationError, value);
    }

    /// <summary>
    /// Event raised when CanEnter changes.
    /// </summary>
    public event EventHandler? CanEnterChanged;

    /// <summary>
    /// Event raised when IsValid changes.
    /// </summary>
    public event EventHandler? IsValidChanged;

    /// <summary>
    /// Called when the step becomes active.
    /// Override to load data, restore from project, etc.
    /// </summary>
    public virtual Task OnEnterAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Called when leaving this step (going forward or backward).
    /// Override to persist data to project, cleanup, etc.
    /// </summary>
    public virtual Task OnExitAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Validates the step's current state.
    /// Called before allowing forward navigation.
    /// </summary>
    public virtual async Task<bool> ValidateAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        ValidationError = null;
        IsValid = true;
        return await Task.FromResult(true);
    }

    /// <summary>
    /// Resets the step to its initial state.
    /// </summary>
    public virtual void Reset()
    {
        IsValid = false;
        ValidationError = null;
    }

    /// <summary>
    /// Helper to notify that CanEnter has changed.
    /// </summary>
    protected void NotifyCanEnterChanged() => CanEnterChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Helper to notify that IsValid has changed.
    /// </summary>
    protected void NotifyIsValidChanged() => IsValidChanged?.Invoke(this, EventArgs.Empty);
}