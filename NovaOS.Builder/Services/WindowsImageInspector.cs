using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using NovaOS.Builder.Models;
using NovaOS.Shared.Contracts;

namespace NovaOS.Builder.Services;

public class WindowsImageInspector : IWindowsImageInspector
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(10);

    private static string PsQuote(string path) => "'" + path.Replace("'", "''") + "'";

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

        bool isIso = isoOrWimPath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase);

        // Unique working directory per inspection (concurrency-safe).
        var workDir = Path.Combine(Path.GetTempPath(), $"nova_inspect_{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDir);
        var outFile = Path.Combine(workDir, "dism_out.txt");
        var errFile = Path.Combine(workDir, "dism_err.txt");
        var ecFile = Path.Combine(workDir, "dism_ec.txt");

        string script;
        if (isIso)
        {
            script = $@"
$ErrorActionPreference = 'Stop'
$iso = {PsQuote(isoOrWimPath)}
$workDir = {PsQuote(workDir)}
$outFile = {PsQuote(outFile)}
$errFile = {PsQuote(errFile)}
$ecFile  = {PsQuote(ecFile)}
Remove-Item -Path $outFile,$errFile,$ecFile -ErrorAction SilentlyContinue
try {{
    $img = Mount-DiskImage -ImagePath $iso -PassThru
    $vol = $img | Get-Volume
    $drive = $vol.DriveLetter
    $mount = $drive + ':\'
    $found = $null
    foreach ($n in @('install.wim','install.esd')) {{
        $c = Get-ChildItem -Path ($mount + 'sources') -Filter $n -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($c) {{ $found = $c.FullName; break }}
    }}
    if (-not $found) {{
        throw 'NO_INSTALL_IMAGE'
    }}
    # First pass: list all indexes
    & dism.exe /English /Get-ImageInfo /ImageFile:""$found"" 1> $outFile 2> $errFile
    $ec = $LASTEXITCODE
    $ec | Out-File -FilePath $ecFile -Encoding ascii
    if ($ec -eq 0) {{
        # Parse index numbers from summary
        $idxNums = [regex]::Matches((Get-Content $outFile -Raw), '(?m)^Index\s*:\s*(\d+)') | ForEach-Object {{ $_.Groups[1].Value }}
        foreach ($i in $idxNums) {{
            # Second pass per index for Architecture/Version
            ""`n=====INDEX:$i====="" | Out-File -FilePath $outFile -Append -Encoding utf8
            & dism.exe /English /Get-ImageInfo /ImageFile:""$found"" /Index:$i 1>> $outFile 2>> $errFile
        }}
    }}
    ""NOVA_IMAGE_PATH=$found"" | Out-File -FilePath $outFile -Append -Encoding utf8
}} catch {{
    $_.ToString() | Out-File -FilePath $errFile -Append -Encoding utf8
    if (-not (Test-Path $ecFile)) {{ '1' | Out-File -FilePath $ecFile -Encoding ascii }}
}} finally {{
    try {{ Dismount-DiskImage -ImagePath $iso | Out-Null }} catch {{}}
}}
exit 0
";
        }
        else
        {
            script = $@"
$ErrorActionPreference = 'Stop'
$src = {PsQuote(isoOrWimPath)}
$outFile = {PsQuote(outFile)}
$errFile = {PsQuote(errFile)}
$ecFile  = {PsQuote(ecFile)}
Remove-Item -Path $outFile,$errFile,$ecFile -ErrorAction SilentlyContinue
try {{
    & dism.exe /English /Get-ImageInfo /ImageFile:""$src"" 1> $outFile 2> $errFile
    $ec = $LASTEXITCODE
    $ec | Out-File -FilePath $ecFile -Encoding ascii
    ""NOVA_IMAGE_PATH=$src"" | Out-File -FilePath $outFile -Append -Encoding utf8
}} catch {{
    $_.ToString() | Out-File -FilePath $errFile -Append -Encoding utf8
    if (-not (Test-Path $ecFile)) {{ '1' | Out-File -FilePath $ecFile -Encoding ascii }}
}}
exit 0
";
        }

        var (exit, stdout, stderr, dismExit) = await RunElevatedPowerShellAsync(script, workDir, ct);

        if (dismExit != 0 && result.Indexes.Count == 0)
        {
            result.Error = string.IsNullOrWhiteSpace(stderr) ? $"Inspection failed (DISM exit {dismExit})." : stderr.Trim();
        }

        // Parse DISM output
        var blocks = stdout.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var block in blocks)
        {
            if (!block.Contains("Index", StringComparison.OrdinalIgnoreCase) && !block.Contains("=====INDEX", StringComparison.Ordinal)) continue;
            // Detect per-index marker
            int markerIndex = -1;
            foreach (var ml in block.Split('\n'))
            {
                if (ml.Trim().StartsWith("=====INDEX:", StringComparison.Ordinal))
                {
                    var mm = ml.Trim().Substring("=====INDEX:".Length).TrimEnd('=').Trim();
                    int.TryParse(mm, out markerIndex);
                }
            }
            var idx = new WindowsImageIndexInfo();
            if (markerIndex > 0) idx.Index = markerIndex;
            foreach (var line in block.Split('\n'))
            {
                var t = line.Trim();
                ParseField(t, "Index", v => { if (int.TryParse(v, out var n)) idx.Index = n; });
                ParseField(t, "Name", v => idx.Name = v);
                ParseField(t, "Description", v => idx.Description = v);
                ParseField(t, "Size", v => { var num = new string(v.Where(c => char.IsDigit(c)).ToArray()); if (long.TryParse(num, out var b)) idx.SizeBytes = b; });
                ParseField(t, "Version", v => idx.Version = v);
                ParseField(t, "Architecture", v => idx.Architecture = v);
            }
            // Normalize architecture
            var arch = idx.Architecture.Trim();
            if (arch == "9" || arch.Equals("x64", StringComparison.OrdinalIgnoreCase) || arch.Equals("amd64", StringComparison.OrdinalIgnoreCase)) idx.Architecture = "x64";
            else if (arch == "12" || arch.Equals("arm64", StringComparison.OrdinalIgnoreCase)) idx.Architecture = "ARM64";
            else if (arch == "0" || arch.Equals("x86", StringComparison.OrdinalIgnoreCase)) idx.Architecture = "x86";

            if (idx.Index <= 0) continue;

            // Merge into existing entry if present (per-index pass fills Architecture/Version)
            var existing = result.Indexes.FirstOrDefault(e => e.Index == idx.Index);
            if (existing != null)
            {
                if (!string.IsNullOrWhiteSpace(idx.Name)) existing.Name = idx.Name;
                if (!string.IsNullOrWhiteSpace(idx.Description)) existing.Description = idx.Description;
                if (idx.SizeBytes > 0) existing.SizeBytes = idx.SizeBytes;
                if (!string.IsNullOrWhiteSpace(idx.Version)) existing.Version = idx.Version;
                if (!string.IsNullOrWhiteSpace(idx.Architecture) && idx.Architecture != "Unknown") existing.Architecture = idx.Architecture;
                existing.Edition = existing.Name;
            }
            else
            {
                idx.Edition = idx.Name;
                if (string.IsNullOrWhiteSpace(idx.Architecture)) idx.Architecture = "Unknown";
                result.Indexes.Add(idx);
            }
        }

        // Extract discovered image path
        foreach (var line in stdout.Split('\n'))
        {
            if (line.StartsWith("NOVA_IMAGE_PATH=", StringComparison.Ordinal))
            {
                result.ImageFilePath = line.Substring("NOVA_IMAGE_PATH=".Length).Trim();
                break;
            }
        }

        if (dismExit != 0 && result.Indexes.Count == 0)
        {
            if (string.IsNullOrEmpty(result.Error)) result.Error = "DISM failed.";
            return result;
        }

        if (result.Indexes.Count == 0)
        {
            if (string.IsNullOrEmpty(result.Error)) result.Error = "No valid Windows image indexes found.";
            return result;
        }

        var archCandidate = result.Indexes.FirstOrDefault()?.Architecture;
        if (!string.IsNullOrEmpty(archCandidate)) result.Architecture = archCandidate;
        else result.Architecture = "Unknown";
        result.Build = result.Indexes.FirstOrDefault()?.Version ?? "Unknown";
        result.Success = true;
        return result;
    }

    private static void ParseField(string t, string name, Action<string> set)
    {
        if (t.StartsWith(name, StringComparison.OrdinalIgnoreCase))
        {
            var parts = t.Split(':', 2);
            if (parts.Length == 2) set(parts[1].Trim());
        }
    }

    private static async Task<(int ExitCode, string StdOut, string StdErr, int DismExit)> RunElevatedPowerShellAsync(string script, string workDir, CancellationToken ct)
    {
        var scriptPath = Path.Combine(workDir, "run.ps1");
        var outFile = Path.Combine(workDir, "dism_out.txt");
        var errFile = Path.Combine(workDir, "dism_err.txt");
        var ecFile = Path.Combine(workDir, "dism_ec.txt");
        try
        {
            await File.WriteAllTextAsync(scriptPath, script, ct);
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"",
                UseShellExecute = true,
                Verb = "runas",
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            using var p = Process.Start(psi)!;
            // Wait with cancellation + timeout (independent)
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(DefaultTimeout);
            bool cancelled = false;
            bool timedOut = false;
            try
            {
                await p.WaitForExitAsync(timeoutCts.Token);
            }
            catch (OperationCanceledException)
            {
                cancelled = ct.IsCancellationRequested;
                timedOut = !cancelled;
                try { p.Kill(entireProcessTree: true); } catch { }
                try { await p.WaitForExitAsync(CancellationToken.None); } catch { }
            }

            if (cancelled || timedOut)
            {
                return (-1, string.Empty,
                    cancelled ? "Inspection cancelled by user." : "Inspection timed out.",
                    -1);
            }

            var stdout = File.Exists(outFile) ? await File.ReadAllTextAsync(outFile, CancellationToken.None) : string.Empty;
            var stderr = File.Exists(errFile) ? await File.ReadAllTextAsync(errFile, CancellationToken.None) : string.Empty;
            var dismExit = 0;
            if (File.Exists(ecFile))
            {
                var ecText = (await File.ReadAllTextAsync(ecFile, CancellationToken.None)).Trim();
                int.TryParse(ecText, out dismExit);
            }
            return (p.ExitCode, stdout, stderr, dismExit);
        }
        catch (Exception ex)
        {
            // UAC denial or process start failure
            return (-1, string.Empty, ex.Message, -1);
        }
        finally
        {
            // Best-effort cleanup of the whole working directory.
            try { Directory.Delete(workDir, recursive: true); } catch { }
        }
    }
}
