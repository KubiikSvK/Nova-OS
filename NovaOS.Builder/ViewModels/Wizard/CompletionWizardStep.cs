using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NovaOS.Builder.Models;
using NovaOS.Builder.Services;
using NovaOS.Builder.ViewModels.Wizard;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace NovaOS.Builder.ViewModels.Wizard;

/// <summary>
/// Wizard completion step showing build summary and next steps.
/// </summary>
public partial class CompletionWizardStep : WizardStepBase
{
    private readonly IProjectService _projectService;
    private readonly ILocalizationService _loc;

    public override WizardStep StepId => WizardStep.Completion;

    public override string DisplayTitle => _loc.GetString("WizardStepCompletion.Text");

    [ObservableProperty] public partial string BuildSummary { get; set; } = string.Empty;
    [ObservableProperty] public partial string OutputPath { get; set; } = string.Empty;
    [ObservableProperty] public partial string OutputSha256 { get; set; } = string.Empty;
    [ObservableProperty] public partial long FileSizeBytes { get; set; }
    [ObservableProperty] public partial ObservableCollection<string> NextSteps { get; set; } = new();

    public CompletionWizardStep(IProjectService projectService, ILocalizationService loc)
    {
        _projectService = projectService;
        _loc = loc;
        CanEnter = true;
    }

    public override async Task OnEnterAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        BuildSummary = _loc.GetString("CompletionBuildSummary.Text");
        OutputPath = project.Output.OutputDirectory;
        OutputFileName = project.Output.OutputFileName;

        var fullPath = Path.Combine(project.Output.OutputDirectory, project.Output.OutputFileName);
        if (File.Exists(fullPath))
        {
            var fi = new FileInfo(fullPath);
            FileSizeBytes = fi.Length;
            OutputSha256 = await ComputeSha256Async(fullPath);
        }

        NextSteps.Clear();
        NextSteps.Add(_loc.GetString("CompletionStepInstall.Text"));
        NextSteps.Add(_loc.GetString("CompletionStepUsb.Text"));
        NextSteps.Add(_loc.GetString("CompletionStepVerify.Text"));
        NextSteps.Add(_loc.GetString("CompletionStepShare.Text"));

        await Task.CompletedTask;
    }

    public override async Task OnExitAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        await _projectService.SaveCurrentAsync();
    }

    public override async Task<bool> ValidateAsync(BuildProject project, CancellationToken cancellationToken = default)
    {
        ValidationError = null;
        IsValid = true;
        return true;
    }

    public override void Reset()
    {
        base.Reset();
        BuildSummary = string.Empty;
        OutputPath = string.Empty;
        OutputSha256 = string.Empty;
        FileSizeBytes = 0;
        NextSteps.Clear();
    }

    [ObservableProperty] public partial string OutputFileName { get; set; } = string.Empty;

    private static async Task<string> ComputeSha256Async(string filePath)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        using var fs = File.OpenRead(filePath);
        var hash = await sha.ComputeHashAsync(fs);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}