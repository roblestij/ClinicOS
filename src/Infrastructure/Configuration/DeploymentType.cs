namespace OS.Infrastructure.Configuration;

/// <summary>
/// Represents the deployment type of the ClinicOS application.
/// 
/// This enum defines how the application is deployed in production.
/// Only relevant when LicenseMode is Commercial.
/// 
/// See CLINICOS_LICENSE_CONTRACT.md for complete specifications.
/// </summary>
public enum DeploymentType
{
    /// <summary>Unknown or uninitialized deployment type.</summary>
    Unknown = 0,

    /// <summary>
    /// Standalone deployment.
    /// 
    /// Characteristics:
    /// - Single machine deployment
    /// - No network integration
    /// - Local database only
    /// - Single user or limited users on same machine
    /// - Independent operation
    /// 
    /// Only valid when LicenseMode is Commercial.
    /// Must be combined with UserRole (Admin or User).
    /// </summary>
    Standalone = 1,

    /// <summary>
    /// LAN (Local Area Network) deployment.
    /// 
    /// Characteristics:
    /// - Multiple machines on local network
    /// - Centralized database
    /// - Multiple concurrent users
    /// - Data synchronization across network
    /// - Administrative coordination
    /// 
    /// Only valid when LicenseMode is Commercial.
    /// Must be combined with UserRole (Admin or User).
    /// </summary>
    Lan = 2
}
