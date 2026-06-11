using System.Runtime.Versioning;
using OS.Application.Interfaces;
using OS.Core.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using Serilog;

namespace OS.Infrastructure.Services;

/// <summary>
/// Guards access to admin module based on license role and compliance.
/// Implements permission checks for administrative features.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class AdminModuleGuard : IAdminModuleGuard
{
    private readonly ILicenseService _licenseService;
    private readonly IComplianceChecker _complianceChecker;
    private readonly IEquipmentAuthorizationService _equipmentService;
    private readonly IReadOnlyModeService _readOnlyMode;

    public AdminModuleGuard(
        ILicenseService licenseService,
        IComplianceChecker complianceChecker,
        IEquipmentAuthorizationService equipmentService,
        IReadOnlyModeService readOnlyMode)
    {
        _licenseService = licenseService ?? throw new ArgumentNullException(nameof(licenseService));
        _complianceChecker = complianceChecker ?? throw new ArgumentNullException(nameof(complianceChecker));
        _equipmentService = equipmentService ?? throw new ArgumentNullException(nameof(equipmentService));
        _readOnlyMode = readOnlyMode ?? throw new ArgumentNullException(nameof(readOnlyMode));
    }

    /// <summary>
    /// Checks if current license allows admin module access.
    /// </summary>
    public bool CanAccessAdminModule()
    {
        var license = _licenseService.Current;

        // Check if license is active
        if (license.Status != LicenseStatus.Active)
        {
            Log.Warning("Admin module access denied: License not active. Status: {Status}", license.Status);
            return false;
        }

        // Check if license is in read-only or expired state
        if (_readOnlyMode.IsReadOnlyMode)
        {
            Log.Warning("Admin module access denied: System in read-only mode");
            return false;
        }

        // Enforce explicit admin role on the license
        if (!string.Equals(license.Role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            Log.Warning("Admin module access denied: License role is not Admin. Role: {Role}", license.Role);
            return false;
        }

        if (license.AccessLevel != DataAccessLevel.ReadWrite)
        {
            Log.Warning("Admin module access denied: License access level is not ReadWrite");
            return false;
        }

        Log.Information("Admin module access granted for license {LicenseId}", license.LicenseId);
        return true;
    }

    /// <summary>
    /// Gets reason why admin access is denied.
    /// </summary>
    public string? GetAccessDenialReason()
    {
        if (CanAccessAdminModule())
            return null;

        var license = _licenseService.Current;

        if (license.Status != LicenseStatus.Active)
            return $"License is not active: {license.Status}";

        if (_readOnlyMode.IsReadOnlyMode)
            return $"System in read-only mode. {_readOnlyMode.Reason}";

        if (!string.Equals(license.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            return "License role does not permit admin module access";

        if (license.AccessLevel != DataAccessLevel.ReadWrite)
            return "License access level does not permit administration";

        return "Access denied";
    }

    /// <summary>
    /// Checks if admin can authorize new equipment.
    /// Requires: Active license, personnel registered, equipment limit not reached.
    /// </summary>
    public async Task<bool> CanAuthorizeEquipmentAsync()
    {
        // First check: Can access admin module at all
        if (!CanAccessAdminModule())
            return false;

        // Second check: Compliance (personnel registered)
        if (!await _complianceChecker.HasRegisteredPersonnelAsync())
        {
            Log.Warning("Equipment authorization denied: No personnel registered");
            return false;
        }

        // Third check: Equipment limit not reached
        var (authorized, maximum) = await _equipmentService.GetEquipmentCountAsync();
        if (authorized >= maximum)
        {
            Log.Warning("Equipment authorization denied: License limit reached ({Authorized}/{Maximum})",
                authorized, maximum);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Gets reason why equipment authorization is blocked.
    /// </summary>
    public async Task<string?> GetAuthorizationBlockReasonAsync()
    {
        if (await CanAuthorizeEquipmentAsync())
            return null;

        var denialReason = GetAccessDenialReason();
        if (denialReason != null)
            return denialReason;

        if (!await _complianceChecker.HasRegisteredPersonnelAsync())
            return "Requisito de Cumplimiento: Debe registrar al menos a un miembro del personal médico antes de autorizar estaciones de trabajo";

        var (authorized, maximum) = await _equipmentService.GetEquipmentCountAsync();
        if (authorized >= maximum)
            return $"Límite de equipos alcanzado: {authorized}/{maximum}";

        return "Autorización de equipos bloqueada";
    }

    /// <summary>
    /// Checks if a specific admin feature is available.
    /// </summary>
    public bool IsFeatureAvailable(AdminFeature feature)
    {
        // Base check: Can access admin module
        if (!CanAccessAdminModule())
            return false;

        // Feature-specific checks
        return feature switch
        {
            AdminFeature.AuthorizeEquipment => true,  // Must check separately with CanAuthorizeEquipmentAsync
            AdminFeature.ManageUsers => true,
            AdminFeature.ViewAuditLogs => true,
            AdminFeature.SystemConfiguration => true,
            AdminFeature.ManageLicense => true,
            AdminFeature.ManagePersonnel => true,
            AdminFeature.DataManagement => true,
            _ => false
        };
    }
}
