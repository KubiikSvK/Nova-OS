using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

public static class TweakCatalog
{
    public static IReadOnlyList<TweakDefinition> All { get; } = new List<TweakDefinition>
    {
        // ── Privacy ──────────────────────────────────────────────────────
        new() { Key="telemetry.disable", Name="Disable telemetry services", Description="Disables DiagTrack and dmwappushservice.", Category=TweakCategory.Privacy, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="advertising.disable", Name="Disable Advertising ID", Description="Disables advertising ID and tracking hooks.", Category=TweakCategory.Privacy, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="consumerexp.remove", Name="Remove Consumer Experience", Description="Removes suggested apps and consumer content.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="telemetry.allowtelemetry.zero", Name="Set AllowTelemetry=0", Description="Sets registry AllowTelemetry to 0 (security policy).", Category=TweakCategory.Privacy, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="ceip.disable", Name="Disable CEIP scheduled tasks", Description="Disables Customer Experience Improvement Program tasks.", Category=TweakCategory.Privacy, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },

        // ── Debloat (offline image) ─────────────────────────────────────
        new() { Key="xbox.remove", Name="Remove Xbox components", Description="Removes Xbox app and related services (not needed for gaming via Steam).", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=false, RecommendedForEveryday=true },
        new() { Key="onedrive.remove", Name="Remove OneDrive", Description="Removes OneDrive from the image.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="edge.remove", Name="Remove Edge (post-install)", Description="Removes Microsoft Edge after first logon via NØVA.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="cortana.remove", Name="Remove Cortana", Description="Removes Cortana package from the image.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="widgets.remove", Name="Remove Widgets", Description="Removes Windows Widgets (News and Interests).", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="mediaplayer.remove", Name="Remove Windows Media Player", Description="Removes Windows Media Player capability.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=false, RecommendedForEveryday=false },
        new() { Key="store.remove", Name="Remove Microsoft Store", Description="Removes Microsoft Store from the image.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=false, RecommendedForEveryday=false },
        new() { Key="games.remove", Name="Remove inbox games", Description="Removes pre-installed games (Solitaire, etc.).", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },

        // ── Performance ──────────────────────────────────────────────────
        new() { Key="search.optimize", Name="Optimize Windows Search", Description="Optimizes search indexing for NVMe storage.", Category=TweakCategory.Performance, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="services.optimize", Name="Optimize background services", Description="Disables non-essential background services for lower latency.", Category=TweakCategory.Services, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=false, RecommendedForEveryday=false },
        new() { Key="power.highperf", Name="Set High Performance power plan", Description="Activates High Performance power plan.", Category=TweakCategory.Performance, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="visualfx.reduce", Name="Reduce visual effects", Description="Disables animations for better responsiveness.", Category=TweakCategory.Performance, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },

        // ── Gaming ───────────────────────────────────────────────────────
        new() { Key="gaming.gamebar.disable", Name="Disable Game Bar", Description="Disables Xbox Game Bar overlay.", Category=TweakCategory.Gaming, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=false, RecommendedForEveryday=true },
        new() { Key="gaming.hags.enable", Name="Enable Hardware-Accelerated GPU Scheduling", Description="Enables HAGS for lower latency.", Category=TweakCategory.Gaming, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="gaming.fullscreenopt.disable", Name="Disable fullscreen optimizations", Description="Disables fullscreen optimizations for better gaming performance.", Category=TweakCategory.Gaming, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=false, RecommendedForEveryday=false },
        new() { Key="gaming.vrr.enable", Name="Enable Variable Refresh Rate", Description="Enables VRR support in display settings.", Category=TweakCategory.Gaming, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },

        // ── Streaming ────────────────────────────────────────────────────
        new() { Key="streaming.obs.deps", Name="Preserve OBS dependencies", Description="Keeps audio/capture components required by OBS.", Category=TweakCategory.Compatibility, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=false, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="streaming.audio.enhance", Name="Optimize audio for streaming", Description="Configures audio endpoints for low-latency capture.", Category=TweakCategory.Performance, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Low, RecommendedForGaming=false, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },
        new() { Key="streaming.capture.keep", Name="Preserve GameDVR capture", Description="Keeps GameDVR for streaming capture (streaming profile only).", Category=TweakCategory.Compatibility, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=false, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },

        // ── Branding ─────────────────────────────────────────────────────
        new() { Key="branding.nova", Name="Apply NØVA branding", Description="Applies NØVA OS branding (wallpaper, lock screen, boot logo, accent color) to the image.", Category=TweakCategory.Branding, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="branding.wallpaper", Name="Apply custom wallpaper", Description="Copies custom wallpaper into the image and sets it as default.", Category=TweakCategory.Branding, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="branding.lockscreen", Name="Apply custom lock screen", Description="Copies custom lock screen image into the image.", Category=TweakCategory.Branding, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="branding.bootlogo", Name="Apply custom boot logo", Description="Replaces boot logo (requires ADK tools).", Category=TweakCategory.Branding, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="branding.accent", Name="Apply accent color", Description="Sets NØVA accent color (Cosmic Purple #7C3AED) as system accent.", Category=TweakCategory.Branding, Target=TweakApplicationTarget.PostInstall, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },

        // ── Bloatware removal (AppX packages) ────────────────────────────
        new() { Key="bloat.teams.remove", Name="Remove Teams (personal)", Description="Removes Microsoft Teams (personal) AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.skype.remove", Name="Remove Skype", Description="Removes Skype AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.mail.remove", Name="Remove Mail & Calendar", Description="Removes Mail and Calendar AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.people.remove", Name="Remove People", Description="Removes People AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.news.remove", Name="Remove News", Description="Removes News AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.weather.remove", Name="Remove Weather", Description="Removes Weather AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.maps.remove", Name="Remove Maps", Description="Removes Maps AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.zune.remove", Name="Remove Groove/Zune", Description="Removes Groove Music and Movies & TV AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.feedback.remove", Name="Remove Feedback Hub", Description="Removes Feedback Hub AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.gethelp.remove", Name="Remove Get Help", Description="Removes Get Help AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="bloat.yourphone.remove", Name="Remove Phone Link", Description="Removes Phone Link (Your Phone) AppX.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },

        // ── Offline account / OOBE ──────────────────────────────────────
        new() { Key="oobe.localaccount", Name="Force local account (no MSA)", Description="Bypasses Microsoft account requirement during OOBE; creates local account.", Category=TweakCategory.Privacy, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="oobe.skipnetwork", Name="Skip network during OOBE", Description="Allows OOBE to proceed without network connection.", Category=TweakCategory.Privacy, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="oobe.skipprivacy", Name="Skip privacy questions", Description="Skips privacy experience questions during OOBE.", Category=TweakCategory.Privacy, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="onedrive.disable", Name="Disable OneDrive (offline)", Description="Disables OneDrive sync and removes from Explorer.", Category=TweakCategory.Debloat, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Medium, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=false },

        // ── Services & scheduled tasks ──────────────────────────────────
        new() { Key="services.diagsvc.disable", Name="Disable Diagnostic services", Description="Disables DiagTrack and diagnostic policy service.", Category=TweakCategory.Services, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="tasks.ceip.disable", Name="Disable CEIP tasks", Description="Disables Customer Experience Improvement Program scheduled tasks.", Category=TweakCategory.Services, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },
        new() { Key="tasks.compat.disable", Name="Disable compatibility telemetry", Description="Disables Program Compatibility Assistant telemetry.", Category=TweakCategory.Services, Target=TweakApplicationTarget.OfflineImage, Risk=TweakRisk.Low, RecommendedForGaming=true, RecommendedForGamingStreaming=true, RecommendedForEveryday=true },

        // ── Protected defaults - never disabled ──────────────────────────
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

