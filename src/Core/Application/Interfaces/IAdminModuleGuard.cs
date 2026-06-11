namespace OS.Core.Application.Interfaces;

/// <summary>
/// Guards access to Admin Module based on license role and compliance rules.
/// Determines visibility and functionality of administrative features in UI.
/// </summary>
public interface IAdminModuleGuard
{
    /// <summary>
    /// Checks if current license allows access to admin module.
    /// True if License.Role == "Admin" AND license is not expired/locked.
    /// </summary>
    bool CanAccessAdminModule();

    /// <summary>
    /// Gets the reason why admin module access is denied (if applicable).
    /// Returns null if access is allowed.
    /// </summary>
    string? GetAccessDenialReason();

    /// <summary>
    /// Checks if admin can authorize new equipment.
    /// Requires personnel to be registered first (compliance check).
    /// </summary>
    Task<bool> CanAuthorizeEquipmentAsync();

    /// <summary>
    /// Gets reason why equipment authorization is blocked (if applicable).
    /// </summary>
    Task<string?> GetAuthorizationBlockReasonAsync();

    /// <summary>
    /// Checks if a specific admin feature is available.
    /// </summary>
    bool IsFeatureAvailable(AdminFeature feature);
}

/// <summary>
/// Admin features that can be guarded/restricted
/// </summary>
public enum AdminFeature
{
    /// <summary>Authorize new equipment nodes</summary>
    AuthorizeEquipment = 0,

    /// <summary>Manage user roles and permissions</summary>
    ManageUsers = 1,

    /// <summary>View audit logs</summary>
    ViewAuditLogs = 2,

    /// <summary>System configuration and settings</summary>
    SystemConfiguration = 3,

    /// <summary>License management</summary>
    ManageLicense = 4,

    /// <summary>Personnel registry</summary>
    ManagePersonnel = 5,

    /// <summary>Data backup and recovery</summary>
    DataManagement = 6
}

/// <summary>
/// Checks compliance requirements before allowing critical operations.
/// </summary>
public interface IComplianceChecker
{
    /// <summary>
    /// Checks if hospital has registered at least one personnel member.
    /// Required before authorizing equipment nodes.
    /// </summary>
    Task<bool> HasRegisteredPersonnelAsync();

    /// <summary>
    /// Gets count of registered personnel.
    /// </summary>
    Task<int> GetPersonnelCountAsync();

    /// <summary>
    /// Gets compliance status and any blocking issues.
    /// </summary>
    Task<ComplianceStatus> GetComplianceStatusAsync();
}

/// <summary>
/// Compliance status report
/// </summary>
public class ComplianceStatus
{
    /// <summary>Is system in compliant state</summary>
    public bool IsCompliant { get; set; }

    /// <summary>Number of registered personnel</summary>
    public int PersonnelCount { get; set; }

    /// <summary>Number of authorized equipment</summary>
    public int AuthorizedEquipmentCount { get; set; }

    /// <summary>Maximum equipment allowed by license</summary>
    public int MaxEquipmentAllowed { get; set; }

    /// <summary>List of issues blocking compliance</summary>
    public List<string> BlockingIssues { get; set; } = new();

    /// <summary>List of warnings (non-blocking)</summary>
    public List<string> Warnings { get; set; } = new();
}
