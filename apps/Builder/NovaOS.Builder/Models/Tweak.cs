namespace NovaOS.Builder.Models;

public enum TweakCategory
{
    Privacy = 0,
    Debloat = 1,
    Services = 2,
    Performance = 3,
    Gaming = 4,
    Compatibility = 5,
    Branding = 6
}

public enum TweakApplicationTarget
{
    OfflineImage = 0,   // applied into install.wim during build
    PostInstall = 1      // applied by NØVA Welcome/Control Center after first logon
}

public enum TweakRisk
{
    Low = 0,
    Medium = 1,
    High = 2
}

public sealed class TweakDefinition
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TweakCategory Category { get; set; }
    public TweakApplicationTarget Target { get; set; }
    public TweakRisk Risk { get; set; } = TweakRisk.Low;
    public bool DefaultValue { get; set; }
    public bool RecommendedForGaming { get; set; }
    public bool RecommendedForGamingStreaming { get; set; }
    public bool RecommendedForEveryday { get; set; }
    public bool IsProtected { get; set; } = false; // true = never disable (Defender/Firewall/WU/servicing/recovery)
    public string? ProvisionedAppPackagePattern { get; set; }
}