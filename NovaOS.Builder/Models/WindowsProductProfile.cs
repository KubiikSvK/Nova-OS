namespace NovaOS.Builder.Models;

/// <summary>
/// Maintains a validated, provider-independent description of a Windows download profile.
/// </summary>
public sealed record WindowsProductProfile(
    string Id,
    string Product,
    string Version,
    string Architecture,
    string FidoLanguage,
    string DisplayName,
    bool IsLegacy = false)
{
    public static readonly IReadOnlyList<WindowsProductProfile> Supported = new[]
    {
        new WindowsProductProfile("win11-x64", "Windows 11", "Current", "x64", "English", "Windows 11 (x64) - Current release"),
        new WindowsProductProfile("win11-arm64", "Windows 11", "Current", "arm64", "English", "Windows 11 (ARM64) - Current release"),
        new WindowsProductProfile("win10-x64", "Windows 10", "Current", "x64", "English", "Windows 10 (x64) - Current release (legacy)", true),
    };
}
