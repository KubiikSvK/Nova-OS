namespace NovaOS.ControlCenter.Models;

public class WindowsSourceInfo
{
    public bool IsLoaded { get; set; } = false;
    public string SourcePath { get; set; } = "No media selected";
    public string Architecture { get; set; } = "x64";
    public string Edition { get; set; } = "Pending selection";
    public string ChecksumStatus { get; set; } = "Not Verified";
}
