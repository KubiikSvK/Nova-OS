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

        // If ISO, mount via PowerShell (Mount-DiskImage) and find install.wim/esd
        string workPath = isoOrWimPath;
        string? mountPoint = null;
        bool mounted = false;
        if (isoOrWimPath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var drive = await RunPowerShellAsync($"(Mount-DiskImage -ImagePath '{isoOrWimPath}' -PassThru | Get-Volume).DriveLetter");
                drive = drive.Trim();
                if (!string.IsNullOrEmpty(drive))
                {
                    mountPoint = drive + ":\\";
                    mounted = true;
                    // find install.wim or install.esd
                    var found = await RunPowerShellAsync($"Get-ChildItem -Path '{mountPoint}sources' -Filter 'install.*' | Select-Object -First 1 -ExpandProperty FullName");
                    found = found.Trim();
                    if (File.Exists(found)) workPath = found;
                }
            }
            catch (Exception ex)
            {
                result.Warnings.Add($"ISO mount failed: {ex.Message}");
            }
        }

        if (!File.Exists(workPath))
        {
            result.Error = "No install.wim/esd found.";
            if (mounted && mountPoint != null) await DismountAsync(isoOrWimPath);
            return result;
        }
        result.ImageFilePath = workPath;

        // DISM Get-ImageInfo
        try
        {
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
            await p.WaitForExitAsync(ct);

            // Parse indexes: blocks separated by blank lines containing "Index :"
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
                            // parse "12345 bytes" or "12,345 bytes"
                            var num = new string(sz.Where(c => char.IsDigit(c)).ToArray());
                            if (long.TryParse(num, out var b)) idx.SizeBytes = b;
                        }
                    }
                }
                if (idx.Index > 0) result.Indexes.Add(idx);
            }
        }
        catch (Exception ex)
        {
            result.Warnings.Add($"DISM inspection failed: {ex.Message}");
        }

        // Architecture/build via registry of mounted image not available offline; leave as Unknown unless detected from name
        if (result.Indexes.Count > 0)
        {
            result.Success = true;
        }

        if (mounted && mountPoint != null) await DismountAsync(isoOrWimPath);
        return result;
    }

    private static async Task DismountAsync(string isoPath)
    {
        try { await RunPowerShellAsync($"Dismount-DiskImage -ImagePath '{isoPath}'"); } catch { }
    }

    private static async Task<string> RunPowerShellAsync(string command)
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
        var output = await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
        return output;
    }
}
