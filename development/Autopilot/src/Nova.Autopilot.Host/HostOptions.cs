namespace Nova.Autopilot.Host;

/// <summary>
/// Configuration options for the NØVA Autopilot host.
/// </summary>
public sealed class HostOptions
{
    /// <summary>Path to the SQLite database file.</summary>
    public string DatabasePath { get; set; } = string.Empty;

    /// <summary>Root directory for workspace operations.</summary>
    public string RootDirectory { get; set; } = string.Empty;

    /// <summary>
    /// URL prefix/address the HTTP surface binds to. The default is loopback only
    /// (no public admin API per PROMPT.md §9); overrides require an explicit value.
    /// </summary>
    public string? UrlPrefix { get; set; }

    /// <summary>
    /// When false (default), the host binds to loopback only and refuses to start
    /// on a non-loopback address without an explicit opt-in. Hardened default per
    /// PROMPT.md §9: local/private-network binding by default, no public admin API.
    /// </summary>
    public bool AllowNonLoopbackBinding { get; set; }
}
