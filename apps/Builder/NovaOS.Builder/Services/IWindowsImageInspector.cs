using NovaOS.Builder.Models;
using NovaOS.Shared.Contracts;

namespace NovaOS.Builder.Services;

public interface IWindowsImageInspector
{
    Task<WindowsSourceInspectionResult> InspectAsync(string isoOrWimPath, CancellationToken ct = default);
}

public sealed class WindowsSourceInspectionResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string ImageFilePath { get; set; } = string.Empty;     // path to install.wim/esd inside mounted ISO
    public string SourceType { get; set; } = "Unknown";            // ISO / WIM / ESD
    public string Sha256 { get; set; } = string.Empty;
    public bool Sha256VerifiedAgainstReference { get; set; }
    public List<WindowsImageIndexInfo> Indexes { get; set; } = new();
    public string Architecture { get; set; } = "Unknown";
    public string Build { get; set; } = "Unknown";
    public List<string> Languages { get; set; } = new();
    public long RequiredWorkspaceBytes { get; set; }
    public List<string> Warnings { get; set; } = new();
}

// WindowsImageIndexInfo is now defined in NovaOS.Shared.Contracts
