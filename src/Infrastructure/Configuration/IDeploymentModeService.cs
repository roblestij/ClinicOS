namespace OS.Infrastructure.Configuration;

public interface IDeploymentModeService
{
    // ============ CANONICAL MODEL (NEW) ============
    /// <summary>
    /// Gets the current license mode (Developer, Demo, or Commercial).
    /// </summary>
    LicenseMode CurrentLicenseMode { get; }

    /// <summary>
    /// Gets the current deployment type (Standalone or Lan).
    /// Only populated when CurrentLicenseMode is Commercial.
    /// </summary>
    DeploymentType? CurrentDeploymentType { get; }

    /// <summary>
    /// Gets the current user role (Admin or User).
    /// Only populated when CurrentLicenseMode is Commercial.
    /// </summary>
    UserRole? CurrentUserRole { get; }

    /// <summary>
    /// Gets whether the application is running in a licensed (Commercial) mode.
    /// </summary>
    bool IsLicensed { get; }

    /// <summary>
    /// Gets whether license validation is required based on current mode.
    /// </summary>
    bool RequiresValidation { get; }

    // ============ LEGACY MODEL (DEPRECATED - MAINTAINED FOR COMPATIBILITY) ============
    [Obsolete("Use CurrentLicenseMode, CurrentDeploymentType, and CurrentUserRole instead.")]
    DeploymentMode CurrentMode { get; }

    [Obsolete("Use the combination of CurrentLicenseMode, CurrentDeploymentType, and CurrentUserRole instead.")]
    DeploymentEdition CurrentEdition { get; }

    [Obsolete("Use CurrentLicenseMode == LicenseMode.Developer instead.")]
    bool IsSoftDev { get; }

    [Obsolete("Use CurrentLicenseMode == LicenseMode.Demo instead.")]
    bool IsDemo { get; }

    [Obsolete("Use CurrentDeploymentType == DeploymentType.Standalone instead.")]
    bool IsStandalone { get; }

    [Obsolete("Use CurrentDeploymentType == DeploymentType.Lan instead.")]
    bool IsLan { get; }

    [Obsolete("Use CurrentUserRole == UserRole.Admin instead.")]
    bool IsAdminEdition { get; }

    [Obsolete("Use CurrentUserRole == UserRole.User instead.")]
    bool IsUserEdition { get; }

    [Obsolete("Use the new canonical model properties instead.")]
    DeploymentCapabilities Capabilities { get; }

    // ============ METHODS ============
    void SetLicenseMode(string deploymentMode);
}
