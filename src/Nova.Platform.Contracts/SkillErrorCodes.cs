namespace Nova.Platform.Contracts;

/// <summary>
/// Skill-engine-specific error codes extending the shared set.
/// </summary>
public static class SkillErrorCodes
{
    /// <summary>The operation completed successfully.</summary>
    public const string Success = "Success";

    /// <summary>A required argument was missing, null, or invalid.</summary>
    public const string InvalidArgument = "InvalidArgument";

    /// <summary>The requested skill was not found in the registry.</summary>
    public const string NotFound = "NotFound";

    /// <summary>The skill's metadata does not meet validation requirements.</summary>
    public const string InvalidMetadata = "InvalidMetadata";

    /// <summary>The skill is not approved for use.</summary>
    public const string NotApproved = "NotApproved";

    /// <summary>The skill is incompatible with the current platform/config.</summary>
    public const string Incompatible = "Incompatible";

    /// <summary>Skill installation or update failed.</summary>
    public const string InstallationFailed = "InstallationFailed";

    /// <summary>Skill uninstallation failed.</summary>
    public const string UninstallationFailed = "UninstallationFailed";

    /// <summary>Skill execution failed.</summary>
    public const string ExecutionFailed = "ExecutionFailed";

    /// <summary>Skill discovery/query operation failed.</summary>
    public const string DiscoveryFailed = "DiscoveryFailed";

    /// <summary>Skill registry operation failed.</summary>
    public const string RegistryFailed = "RegistryFailed";

    /// <summary>Skill selection could not be made from candidates.</summary>
    public const string SelectionFailed = "SelectionFailed";
}