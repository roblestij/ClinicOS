using System.Runtime.Versioning;
using OS.Application.Interfaces;
using OS.Core.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using Serilog;

namespace OS.Infrastructure.Services;

/// <summary>
/// Checks compliance requirements for hospital operations.
/// Ensures critical data (personnel, equipment) is registered before sensitive operations.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class ComplianceChecker : IComplianceChecker
{
    private readonly ILicenseService _licenseService;
    private readonly OS.Application.Interfaces.IUnitOfWork _unitOfWork;
    private readonly IEquipmentAuthorizationService _equipmentAuthorizationService;

    public ComplianceChecker(
        ILicenseService licenseService,
        OS.Application.Interfaces.IUnitOfWork unitOfWork,
        IEquipmentAuthorizationService equipmentAuthorizationService)
    {
        _licenseService = licenseService ?? throw new ArgumentNullException(nameof(licenseService));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _equipmentAuthorizationService = equipmentAuthorizationService ?? throw new ArgumentNullException(nameof(equipmentAuthorizationService));
    }

    /// <summary>
    /// Checks if at least one personnel member is registered.
    /// </summary>
    public async Task<bool> HasRegisteredPersonnelAsync()
    {
        try
        {
            var personnelRepository = _unitOfWork.Repository<AuthorizedPersonnel>();
            var count = await personnelRepository.CountAsync(p => p.Status == PersonnelStatus.Active);
            var hasPersonnel = count > 0;
            Log.Information("Personnel compliance check: {HasPersonnel} (Count: {Count})", hasPersonnel, count);
            return hasPersonnel;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error checking personnel registry");
            return false;
        }
    }

    /// <summary>
    /// Gets count of registered personnel.
    /// </summary>
    public async Task<int> GetPersonnelCountAsync()
    {
        try
        {
            var personnelRepository = _unitOfWork.Repository<AuthorizedPersonnel>();
            var count = await personnelRepository.CountAsync(p => p.Status == PersonnelStatus.Active);
            return count;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error getting personnel count");
            return 0;
        }
    }

    /// <summary>
    /// Gets comprehensive compliance status.
    /// </summary>
    public async Task<ComplianceStatus> GetComplianceStatusAsync()
    {
        var status = new ComplianceStatus();

        try
        {
            // Check personnel
            status.PersonnelCount = await GetPersonnelCountAsync();

            // Check license and equipment status
            var license = _licenseService.Current;
            status.MaxEquipmentAllowed = license.MaxHardwareIds;
            var equipmentCount = await _equipmentAuthorizationService.GetEquipmentCountAsync();
            status.AuthorizedEquipmentCount = equipmentCount.authorized;

            // Determine compliance
            status.IsCompliant = status.PersonnelCount > 0 && license.Status == LicenseStatus.Active;

            if (status.PersonnelCount == 0)
            {
                status.BlockingIssues.Add("No personnel registered. Must register at least one doctor/staff member.");
            }

            if (status.AuthorizedEquipmentCount >= status.MaxEquipmentAllowed)
            {
                status.Warnings.Add($"Equipment limit approaching: {status.AuthorizedEquipmentCount}/{status.MaxEquipmentAllowed}");
            }

            if (license.Status != LicenseStatus.Active)
            {
                status.BlockingIssues.Add($"License not active: {license.Status}");
                status.IsCompliant = false;
            }

            Log.Information("Compliance status: IsCompliant={IsCompliant}, Personnel={Personnel}, Equipment={Equipment}/{Max}",
                status.IsCompliant, status.PersonnelCount, status.AuthorizedEquipmentCount, status.MaxEquipmentAllowed);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error getting compliance status");
            status.IsCompliant = false;
            status.BlockingIssues.Add($"Error checking compliance: {ex.Message}");
        }

        return status;
    }
}
