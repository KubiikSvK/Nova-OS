using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

public static class TweakCatalog
{
    public static IReadOnlyList<TweakDefinition> All { get; } = new List<TweakDefinition>
    {
        new() { Key="telemetry.disable", Name="Disable telemetry services", Description="Disables DiagTrack and dmwappushservice.", Category=TweakCategory.Privacy, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="consumerexp.remove", Name="Remove Consumer Experience", Description="Removes suggested apps and consumer content.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true, ProvisionedAppPackagePattern="Microsoft.Windows.ContentDeliveryManager" },
        new() { Key="advertising.disable", Name="Disable Advertising ID", Description="Disables advertising ID and tracking hooks.", Category=TweakCategory.Privacy, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="search.optimize", Name="Optimize Windows Search", Description="Optimizes search indexing for NVMe storage.", Category=TweakCategory.Performance, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="xbox.remove", Name="Remove Xbox components", Description="Removes Xbox app and related services (not needed for gaming via Steam).", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=false, RecommendedForEveryday=true },
        new() { Key="onedrive.remove", Name="Remove OneDrive", Description="Removes OneDrive from the image.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="edge.remove", Name="Remove Edge (post-install)", Description="Removes Microsoft Edge after first logon via NØVA.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="gaming.gamebar.disable", Name="Disable Game Bar", Description="Disables Xbox Game Bar overlay.", Category=TweakCategory.Gaming, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=false, RecommendedForEveryday=true },
        new() { Key="gaming.hags.enable", Name="Enable Hardware-Accelerated GPU Scheduling", Description="Enables HAGS for lower latency.", Category=TweakCategory.Gaming, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="streaming.obs.deps", Name="Preserve OBS dependencies", Description="Keeps audio/capture components required by OBS.", Category=TweakCategory.Compatibility, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=false, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="branding.nova", Name="Apply NØVA branding", Description="Applies NØVA OS branding to the image.", Category=TweakCategory.Branding, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        // Protected defaults - never disabled
        new() { Key="defender.protect", Name="Windows Defender (protected)", Description="Windows Defender remains enabled.", Category=TweakCategory.Compatibility, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.High, IsProtected=true },
        new() { Key="firewall.protect", Name="Windows Firewall (protected)", Description="Windows Firewall remains enabled.", Category=TweakCategory.Compatibility, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.High, IsProtected=true },
        new() { Key="wu.protect", Name="Windows Update (protected)", Description="Windows Update servicing remains enabled.", Category=TweakCategory.Compatibility, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.High, IsProtected=true },
        new() { Key="recovery.protect", Name="Recovery (protected)", Description="Recovery environment remains intact.", Category=TweakCategory.Compatibility, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.High, IsProtected=true },
    };

    public static IEnumerable<TweakDefinition> ForProfile(NovaProfile profile) => profile switch
    {
        NovaProfile.Gaming => All.Where(t => t.RecommendedForGaming || t.IsProtected),
        NovaProfile.GamingAndStreaming => All.Where(t => t.RecommendedForGamingStreaming || t.IsProtected),
        NovaProfile.Everyday => All.Where(t => t.RecommendedForEveryday || t.IsProtected),
        _ => All.Where(t => t.IsProtected)
    };
}