namespace NovaOS.Builder.Services;

public sealed class WindowsIsoDownloadOptions
{
    public string HttpClientName { get; set; } = "WindowsIsoDownload";
    public int BufferSize { get; set; } = 81920;
    public int ProgressReportIntervalMs { get; set; } = 250;
    public bool AllowResume { get; set; } = false; // correctness first; resume is future enhancement
}