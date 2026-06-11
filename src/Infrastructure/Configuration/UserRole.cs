namespace OS.Infrastructure.Configuration;

/// <summary>
/// Represents the user role for the ClinicOS application.
/// 
/// This enum defines the access level and permissions for users.
/// Only relevant when LicenseMode is Commercial.
/// 
/// See CLINICOS_LICENSE_CONTRACT.md for complete specifications.
/// </summary>
public enum UserRole
{
    /// <summary>Unknown or uninitialized user role.</summary>
    Unknown = 0,

    /// <summary>
    /// Administrator role.
    /// 
    /// Permissions:
    /// - Full system access
    /// - User management
    /// - System configuration
    /// - Complete reporting access
    /// - Audit trail access
    /// - Backup and restore operations
    /// - License management
    /// 
    /// Only valid when LicenseMode is Commercial.
    /// Can be combined with DeploymentType (Standalone or Lan).
    /// </summary>
    Admin = 1,

    /// <summary>
    /// Standard user role.
    /// 
    /// Permissions:
    /// - Basic operational access
    /// - Limited to assigned modules
    /// - Personal reports only
    /// - No system configuration
    /// - No user management
    /// - No backup operations
    /// - No license management
    /// 
    /// Only valid when LicenseMode is Commercial.
    /// Can be combined with DeploymentType (Standalone or Lan).
    /// </summary>
    User = 2
}
