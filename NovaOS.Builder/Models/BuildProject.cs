using System.Text.Json.Serialization;
using NovaOS.Builder.Services;
using NovaOS.Shared.Contracts;

namespace NovaOS.Builder.Models;

public enum BuildProjectStatus
{
    NotConfigured = 0,
    Configured = 1,
    ReadyToBuild = 2,
    BuildInProgress = 3,
    BuildCompleted = 4,
    BuildFailed = 5
}

public enum WizardStep
{
    WindowsSource = 1,
    SystemConfiguration = 2,
    BuildIso = 3,
    Completion = 4
}

public class OutputOptions
{
    public string OutputDirectory { get; set; } = string.Empty;
    public string OutputFileName { get; set; } = string.Empty;
}

public class BuildManifest
{
    public Guid BuildId { get; set; } = Guid.NewGuid();
    public DateTime BuildDate { get; set; } = DateTime.UtcNow;
    public string OutputPath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; } = 0;
    public string Sha256 { get; set; } = string.Empty;
    public bool Success { get; set; } = false;
    public string ConfigurationSummary { get; set; } = string.Empty;
}

public class BuildProject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Untitled Project";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
    public WindowsSourceSelection Source { get; set; } = new();
    public NovaConfiguration Configuration { get; set; } = new();
    public OutputOptions Output { get; set; } = new();
    public BrandingOptions Branding { get; set; } = new();
    public WizardStep CurrentStep { get; set; } = WizardStep.WindowsSource;
    public BuildProjectStatus Status { get; set; } = BuildProjectStatus.NotConfigured;
    public List<BuildManifest> History { get; set; } = new();
}

