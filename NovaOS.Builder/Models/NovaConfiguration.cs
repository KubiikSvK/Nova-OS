using System.Text.Json.Serialization;

namespace NovaOS.Builder.Models;

public enum NovaProfile
{
    NotSelected = 0,
    Gaming = 1,
    GamingAndStreaming = 2,
    Everyday = 3
}

public class NovaConfiguration
{
    public int SchemaVersion { get; set; } = 1;
    public NovaProfile SelectedProfile { get; set; } = NovaProfile.NotSelected;
    public bool IsApplied { get; set; } = false;
    public DateTime LastModified { get; set; } = DateTime.UtcNow;
}