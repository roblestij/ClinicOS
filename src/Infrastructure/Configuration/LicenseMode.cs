namespace OS.Infrastructure.Configuration;

/// <summary>
/// Represents the license mode of the ClinicOS application.
/// 
/// This enum is part of the canonical business model and defines the three
/// fundamental license types that determine the application's behavior.
/// 
/// See CLINICOS_LICENSE_CONTRACT.md for complete specifications.
/// </summary>
public enum LicenseMode
{
    /// <summary>Unknown or uninitialized license mode.</summary>
    Unknown = 0,

    /// <summary>
    /// Commercial license mode.
    /// 
    /// Requires:
    /// - Valid license signature (RSA-4096)
    /// - HWID validation
    /// - License expiration validation
    /// - Grace period tracking
    /// - Max nodes capacity validation
    /// 
    /// Must be combined with DeploymentType and UserRole.
    /// </summary>
    Commercial = 1,

    /// <summary>
    /// Developer license mode.
    /// 
    /// Characteristics:
    /// - No HWID validation required
    /// - No expiration validation required
    /// - No capacity validation required
    /// - All modules and features enabled
    /// - Full administrative access
    /// - All database operations permitted
    /// 
    /// Used for development and testing environments.
    /// </summary>
    Developer = 2,

    /// <summary>
    /// Demo/Trial license mode.
    /// 
    /// Characteristics:
    /// - No HWID validation required
    /// - No expiration validation required
    /// - Read-only mode enforced
    /// - Demo dataset used (if available)
    /// - All modules accessible for navigation
    /// - No data modifications permitted
    /// - Productive operations blocked
    /// 
    /// Used for demonstrations and trial periods.
    /// </summary>
    Demo = 3
}
