namespace NovaOS.Shared.Contracts;

public class WindowsImageIndexInfo
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Edition { get; set; } = string.Empty;
    public string Architecture { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
}

public class WindowsSourceSelection
{
    public string IsoPath { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public bool ChecksumCalculated { get; set; } = false;
    public string ImageInspectionStatus { get; set; } = "Not inspected";
    public string SourceType { get; set; } = "Local";
    public string WindowsVersion { get; set; } = string.Empty;
    public string Architecture { get; set; } = string.Empty;
    public string Edition { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public int SelectedImageIndex { get; set; } = -1;
    public List<WindowsImageIndexInfo> ImageIndexes { get; set; } = new();
}