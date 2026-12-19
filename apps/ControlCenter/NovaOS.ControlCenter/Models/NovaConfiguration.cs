using System.Text.Json.Serialization;

namespace NovaOS.ControlCenter.Models;

public enum NovaProfile
{
    NotSelected = 0,
    Gaming = 1,
    GamingAndStreaming = 2,
    Everyday = 3
}

public enum SettingState
{
    Default = 0,
    Configured = 1,
    PendingApplication = 2,
    Applied = 3,
    Failed = 4,
    RequiresRestart = 5
}

public class NovaConfiguration
{
    public int SchemaVersion { get; set; } = 1;
    public NovaProfile SelectedProfile { get; set; } = NovaProfile.Gaming;
    public bool IsApplied { get; set; } = false;
    public DateTime LastModified { get; set; } = DateTime.UtcNow;

    // Profile overrides — individual setting overrides on top of the selected profile.
    public Dictionary<string, bool> SettingOverrides { get; set; } = new();
    public bool HasCustomOverrides { get; set; } = false;
}

public class ConfigurationSetting
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DetailedExplanation { get; set; } = string.Empty;
    public bool CurrentValue { get; set; } = false;
    public bool DefaultValue { get; set; } = false;
    public bool ProfileRecommendedValue { get; set; } = false;
    public SettingState State { get; set; } = SettingState.Default;
    public bool RequiresRestart { get; set; } = false;
    public bool IsReversible { get; set; } = true;
    public string Category { get; set; } = string.Empty;
}

public class ProfileDefinition
{
    public NovaProfile Profile { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public List<string> SettingKeys { get; set; } = new();
}
