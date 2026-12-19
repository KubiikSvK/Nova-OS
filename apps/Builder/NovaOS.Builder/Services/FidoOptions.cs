namespace NovaOS.Builder.Services;

/// <summary>
/// Configuration for invoking the pinned Fido PowerShell script.
/// </summary>
public sealed class FidoOptions
{
    /// <summary>Path to the PowerShell executable (pwsh or powershell.exe).</summary>
    public string PowerShellPath { get; set; } = "powershell.exe";

    /// <summary>Absolute path to the pinned Fido.ps1 script.</summary>
    public string ScriptPath { get; set; } = string.Empty;

    /// <summary>Maximum execution time before the process is terminated.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>Fido release version pinned by NovaOS. Must match the bundled script.</summary>
    public string PinnedVersion { get; set; } = "1.72";

    /// <summary>Upstream source commit the pinned script was taken from.</summary>
    public string SourceCommit { get; set; } = "266084e3765ab8bf96767bd55c51b0ee70934551";
}