using System.Diagnostics;
using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

/// <summary>
/// Applies offline tweaks by removing provisioned AppX packages via DISM.
/// </summary>
public sealed class OfflineTweakApplier
{
    private readonly string _mountDir;
    private readonly TweakDefinition _tweak;
    private readonly IFidoProcessRunner _runner;

    public OfflineTweakApplier(string mountDir, TweakDefinition tweak, IFidoProcessRunner runner)
    {
        _mountDir = mountDir ?? throw new ArgumentNullException(nameof(mountDir));
        _tweak = tweak ?? throw new ArgumentNullException(nameof(tweak));
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
    }

    /// <summary>
    /// Applies the tweak: checks if protected, checks if package exists in the mounted image, removes it if present, verifies removal.
    /// </summary>
    public async Task<TweakApplicationResult> ApplyAsync(CancellationToken cancellationToken = default)
    {
        // 1. Protected check
        if (_tweak.IsProtected)
        {
            return TweakApplicationResult.Failed(-1, "Cannot apply tweak: component is protected.");
        }

        // 2. Check if payload exists
        if (string.IsNullOrWhiteSpace(_tweak.ProvisionedAppPackagePattern))
        {
            // No offline package pattern - considered successful (not needed / descriptive tweak)
            return TweakApplicationResult.NotNeeded;
        }

        var pattern = _tweak.ProvisionedAppPackagePattern;

        // 3. Check if package is present
        var getOutput = await RunGetProvisionedPackagesAsync(cancellationToken);
        if (!IsPackagePresent(getOutput, pattern))
        {
            return TweakApplicationResult.NotNeeded;
        }

        // 4. Remove the package
        var removeResult = await RunRemoveProvisionedPackageAsync(pattern, cancellationToken);
        if (removeResult != 0)
        {
            return TweakApplicationResult.Failed(removeResult, "DISM failed to remove provisioned package.");
        }

        // 5. Verify package is gone
        var verifyOutput = await RunGetProvisionedPackagesAsync(cancellationToken);
        if (IsPackagePresent(verifyOutput, pattern))
        {
            return TweakApplicationResult.Failed(-1, "Package still present after removal attempt.");
        }

        return TweakApplicationResult.Applied;
    }

    private async Task<string> RunGetProvisionedPackagesAsync(CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "dism.exe",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("/Image:" + _mountDir);
        psi.ArgumentList.Add("/Get-ProvisionedAppxPackages");

        var result = await _runner.RunAsync(psi, TimeSpan.FromMinutes(5), cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"DISM Get-ProvisionedAppxPackages failed: {result.StandardError}");
        }

        return result.StandardOutput;
    }

    private async Task<int> RunRemoveProvisionedPackageAsync(string packagePattern, CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "dism.exe",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("/Image:" + _mountDir);
        psi.ArgumentList.Add("/Remove-ProvisionedAppxPackage");
        psi.ArgumentList.Add("/PackageName:" + packagePattern);

        var result = await _runner.RunAsync(psi, TimeSpan.FromMinutes(5), cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"DISM Remove-ProvisionedAppxPackage failed: {result.StandardError}");
        }

        return result.ExitCode;
    }

    private static bool IsPackagePresent(string dismOutput, string packagePattern)
    {
        var lines = dismOutput.Split('\n');
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("Package Identity :", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("DisplayName    :", StringComparison.OrdinalIgnoreCase))
            {
                if (trimmed.Contains(packagePattern, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }
        return false;
    }
}

public enum TweakApplicationStatus
{
    Applied = 0,
    NotNeeded = 1,
    Failed = 2
}

public sealed class TweakApplicationResult
{
    public TweakApplicationStatus Status { get; }
    public int ExitCode { get; }
    public string Reason { get; }

    private TweakApplicationResult(TweakApplicationStatus status, int exitCode, string reason)
    {
        Status = status;
        ExitCode = exitCode;
        Reason = reason;
    }

    public static TweakApplicationResult Applied => new(TweakApplicationStatus.Applied, 0, string.Empty);
    public static TweakApplicationResult NotNeeded => new(TweakApplicationStatus.NotNeeded, 0, string.Empty);
    public static TweakApplicationResult Failed(int exitCode, string reason) => new(TweakApplicationStatus.Failed, exitCode, reason ?? "Unknown failure");

    public bool IsSuccess => Status == TweakApplicationStatus.Applied || Status == TweakApplicationStatus.NotNeeded;
    public bool IsFailure => Status == TweakApplicationStatus.Failed;
}
