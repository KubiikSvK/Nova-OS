namespace NovaOS.ControlCenter.Models;

public class ProjectStatus
{
    public string ProjectName { get; set; } = "NØVA OS";
    public string Version { get; set; } = "0.1.0-alpha";
    public string TargetBuild { get; set; } = "Windows 11 24H2 (Build 26100)";
    public string StatusText { get; set; } = "Not configured";
    public DateTime LastModified { get; set; } = DateTime.Now;
}