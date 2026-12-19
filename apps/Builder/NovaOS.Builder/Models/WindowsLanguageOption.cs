namespace NovaOS.Builder.Models;

/// <summary>
/// Maps an application/UI locale to the exact language identifier Fido expects.
/// </summary>
public sealed record WindowsLanguageOption(
    string Locale,          // e.g. "cs-CZ"
    string DisplayName,     // localized UI label
    string FidoLanguage)    // exact Fido -Lang value
{
    public static readonly IReadOnlyList<WindowsLanguageOption> Supported = new[]
    {
        new WindowsLanguageOption("cs-CZ", "Čeština", "Czech"),
        new WindowsLanguageOption("sk-SK", "Slovenčina", "Slovak"),
        new WindowsLanguageOption("en-US", "English", "English"),
    };
}
