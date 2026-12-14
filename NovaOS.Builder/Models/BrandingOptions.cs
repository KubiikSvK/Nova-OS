namespace NovaOS.Builder.Models;

public sealed class BrandingOptions
{
    public string WallpaperPath { get; set; } = string.Empty;
    public string LockScreenPath { get; set; } = string.Empty;
    public string BootLogoPath { get; set; } = string.Empty;
    public string AccentColorHex { get; set; } = "#7C3AED"; // Cosmic Purple
    public string BrandName { get; set; } = "NØVA OS";
    public bool ApplyWallpaper { get; set; } = true;
    public bool ApplyLockScreen { get; set; } = true;
    public bool ApplyBootLogo { get; set; } = true;
    public bool ApplyAccentColor { get; set; } = true;
}
