using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

public class WindowsImageInspector : IWindowsImageInspector
{
    public async Task<WindowsSourceInspectionResult> InspectAsync(string isoOrWimPath, CancellationToken ct = default)
    {
        var result = new WindowsSourceInspectionResult { SourceType = Path.GetExtension(isoOrWimPath).TrimStart('.').ToUpperInvariant() };
        if (!File.Exists(isoOrWimPath))
        {
            result.Error = "File not found.";
            return result;
        }

        // SHA-256
        try
        {
            using var sha = SHA256.Create();
            using var fs = File.OpenRead(isoOrWimPath);
            var hash = await sha.ComputeHashAsync(fs, ct);
            result.Sha256 = Convert.ToHexString(hash).ToLowerInvariant();
        }
        catch (Exception ex)
        {
            result.Warnings.Add($"SHA-256 failed: {ex.Message}");
        }

        string workPath = isoOrWimPath;
        string? mountPoint = null;
        bool mounted = false;
        try
        {
            if (isoOrWimPath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))
            {
                var drive = await RunPowerShellAsync($"(Mount-DiskImage -ImagePath '{isoOrWimPath.Replace("'", "''")}' -PassThru | Get-Volume).DriveLetter", ct);
                drive = drive.Trim();
                if (!string.IsNullOrEmpty(drive))
                {
                    mountPoint = drive + ":\\";
                    mounted = true;
                    var found = await RunPowerShellAsync($"Get-ChildItem -Path '{mountPoint}sources' -Filter 'install.wim' -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName; Get-ChildItem -Path '{mountPoint}sources' -Filter 'install.esd' -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName", ct);
                    found = found.Trim().Split('\n').FirstOrDefault(x => File.Exists(x.Trim()))?.Trim();
                    if (!string.IsNullOrEmpty(found) && File.Exists(found)) workPath = found;
                }
            }

            if (!File.Exists(workPath))
            {
                result.Error = "No install.wim/esd found.";
                return result;
            }
            result.ImageFilePath = workPath;

            // DISM Get-ImageInfo
            var psi = new ProcessStartInfo
            {
                FileName = "dism.exe",
                Arguments = $"/Get-ImageInfo /ImageFile:\"{workPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi)!;
            var output = await p.StandardOutput.ReadToEndAsync(ct);
            var err = await p.StandardError.ReadToEndAsync(ct);
            await p.WaitForExitAsync(ct);
            if (p.ExitCode != 0)
            {
                result.Warnings.Add($"DISM exited {p.ExitCode}: {err}");
            }

            var blocks = output.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var block in blocks)
            {
                if (!block.Contains("Index", StringComparison.OrdinalIgnoreCase)) continue;
                var idx = new WindowsImageIndexInfo();
                foreach (var line in block.Split('\n'))
                {
                    var t = line.Trim();
                    if (t.StartsWith("Index", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = t.Split(':', 2);
                        if (parts.Length == 2 && int.TryParse(parts[1].Trim(), out var n)) idx.Index = n;
                    }
                    else if (t.StartsWith("Name", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = t.Split(':', 2);
                        if (parts.Length == 2) idx.Name = parts[1].Trim();
                    }
                    else if (t.StartsWith("Description", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = t.Split(':', 2);
                        if (parts.Length == 2) idx.Description = parts[1].Trim();
                    }
                    else if (t.StartsWith("Size", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = t.Split(':', 2);
                        if (parts.Length == 2)
                        {
                            var sz = parts[1].Trim();
                            var num = new string(sz.Where(c => char.IsDigit(c)).ToArray());
                            if (long.TryParse(num, out var b)) idx.SizeBytes = b;
                        }
                    }
                    else if (t.StartsWith("Version", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = t.Split(':', 2);
                        if (parts.Length == 2) idx.Version = parts[1].Trim();
                    }
                    else if (t.StartsWith("Architecture", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = t.Split(':', 2);
                        if (parts.Length == 2) idx.Architecture = parts[1].Trim();
                    }
                }
                if (idx.Index > 0)
                {
                    idx.Edition = idx.Name;
                    // Get detailed info per index for architecture/version if missing
                    if (string.IsNullOrEmpty(idx.Architecture) || string.IsNullOrEmpty(idx.Version))
                    {
                        try
                        {
                            var detail = await RunPowerShellAsync($"dism.exe /Get-ImageInfo /ImageFile:\"{workPath}\" /Index:{idx.Index}", ct);
                            foreach (var line in detail.Split('\n'))
                            {
                                var t = line.Trim();
                                if (t.StartsWith("Architecture", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(idx.Architecture))
                                {
                                    var parts = t.Split(':', 2);
                                    if (parts.Length == 2) idx.Architecture = parts[1].Trim();
                                }
                                else if (t.StartsWith("Version", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(idx.Version))
                                {
                                    var parts = t.Split(':', 2);
                                    if (parts.Length == 2) idx.Version = parts[1].Trim();
                                }
                            }
                        }
                        catch { }
                    }
                    result.Indexes.Add(idx);
                }
            }

            // Architecture detection from image metadata (not filename)
            var archCandidate = result.Indexes.FirstOrDefault()?.Architecture;
            if (!string.IsNullOrEmpty(archCandidate)) result.Architecture = archCandidate;
            else result.Architecture = "Unknown";

            if (result.Indexes.Count > 0) result.Success = true;
            // Build/version from image metadata, not first edition name
            result.Build = result.Indexes.FirstOrDefault()?.Version ?? "Unknown";
        }
        finally
        {
            if (mounted && mountPoint != null)
            {
                try { await RunPowerShellAsync($"Dismount-DiskImage -ImagePath '{isoOrWimPath.Replace("'", "''")}'", CancellationToken.None); } catch { }
            }
        }
        return result;
    }

    private static async Task<string> RunPowerShellAsync(string command, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -Command \"{command}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var p = Process.Start(psi)!;
        var output = await p.StandardOutput.ReadToEndAsync(ct);
        await p.WaitForExitAsync(ct);
        return output;
    }
}
