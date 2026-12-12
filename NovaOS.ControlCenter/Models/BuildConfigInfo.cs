namespace NovaOS.ControlCenter.Models;

public class BuildConfigInfo
{
    public string PresetName { get; set; } = "Not configured";
    public int ComponentsSelected { get; set; } = 0;
    public int TweaksEnabled { get; set; } = 0;
    public bool TelemetryStripped { get; set; } = false;
    public bool ModernAppsOptimized { get; set; } = false;
}