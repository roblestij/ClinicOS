using System.Runtime.Versioning;
using OS.Application.Interfaces;
using OS.Core.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interfaces;
using Serilog;

namespace OS.Infrastructure.Services;

/// <summary>
/// Manages authorization of secondary nodes (Doctor/Staff computers) in LAN deployment.
/// Controls which HWIDs are allowed to connect to the hospital network.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class EquipmentAuthorizationService : IEquipmentAuthorizationService
{
    private readonly ILicenseService _licenseService;
    private readonly OS.Application.Interfaces.IUnitOfWork _unitOfWork;

    public EquipmentAuthorizationService(
        ILicenseService licenseService,
        OS.Application.Interfaces.IUnitOfWork unitOfWork)
    {
        _licenseService = licenseService ?? throw new ArgumentNullException(nameof(licenseService));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    /// <summary>
    /// Authorizes a new equipment to connect to the hospital network.
    /// </summary>
    public async Task<AuthorizedEquipmentDto> AuthorizeEquipmentAsync(
        string machineName,
        string hwid,
        Guid? assignedUserId = null,
        string? adminNote = null)
    {
        try
        {
            var license = _licenseService.Current;

            // Check license allows new equipment
            var (authorized, maximum) = await GetEquipmentCountAsync();
            if (authorized >= maximum)
            {
                var msg = $"License maximum equipment reached: {authorized}/{maximum}";
                Log.Error(msg);
                throw new InvalidOperationException(msg);
            }

            // Create new equipment
            var equipment = new AuthorizedEquipment
            {
                Id = Guid.NewGuid(),
                MachineName = machineName,
                HWID = hwid,
                AuthorizedAtUtc = DateTime.UtcNow,
                AssignedUserId = assignedUserId,
                IsActive = true,
                AdminNote = adminNote
            };

            // Save to database
            var equipmentRepo = _unitOfWork.Repository<AuthorizedEquipment>();
            await equipmentRepo.AddAsync(equipment);
            await _unitOfWork.SaveChangesAsync();

            Log.Information("Equipment authorized: MachineName={MachineName}, HWID={HWID}, AssignedUser={UserId}",
                machineName, hwid, assignedUserId);

            return MapToDto(equipment);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error authorizing equipment");
            throw;
        }
    }

    /// <summary>
    /// Gets all authorized equipment in the network.
    /// </summary>
    public async Task<IEnumerable<AuthorizedEquipmentDto>> GetAllAuthorizedEquipmentAsync()
    {
        try
        {
            var equipmentRepo = _unitOfWork.Repository<AuthorizedEquipment>();
            var equipment = await equipmentRepo.GetAllAsync();
            return equipment.Select(MapToDto).ToList();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error retrieving authorized equipment");
            return Enumerable.Empty<AuthorizedEquipmentDto>();
        }
    }

    /// <summary>
    /// Checks if a given HWID is authorized.
    /// </summary>
    public async Task<bool> IsEquipmentAuthorizedAsync(string hwid)
    {
        try
        {
            var equipmentRepo = _unitOfWork.Repository<AuthorizedEquipment>();
            var equipment = (await equipmentRepo.FindAsync(e => e.HWID == hwid && e.IsActive)).FirstOrDefault();
            return equipment != null;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error checking equipment authorization for HWID: {HWID}", hwid);
            return false;
        }
    }

    /// <summary>
    /// Gets authorized equipment details by HWID.
    /// </summary>
    public async Task<AuthorizedEquipmentDto?> GetAuthorizedEquipmentByHwidAsync(string hwid)
    {
        try
        {
            var equipmentRepo = _unitOfWork.Repository<AuthorizedEquipment>();
            var equipment = (await equipmentRepo.FindAsync(e => e.HWID == hwid && e.IsActive)).FirstOrDefault();
            return equipment != null ? MapToDto(equipment) : null;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error getting authorized equipment by HWID: {HWID}", hwid);
            return null;
        }
    }

    /// <summary>
    /// Deauthorizes an equipment.
    /// </summary>
    public async Task DeauthorizeEquipmentAsync(Guid equipmentId)
    {
        try
        {
            var equipmentRepo = _unitOfWork.Repository<AuthorizedEquipment>();
            var equipment = await equipmentRepo.GetByIdAsync(equipmentId);
            
            if (equipment != null)
            {
                equipment.IsActive = false;
                await equipmentRepo.UpdateAsync(equipment);
                await _unitOfWork.SaveChangesAsync();

                Log.Information("Equipment deauthorized: Id={EquipmentId}", equipmentId);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error deauthorizing equipment");
            throw;
        }
    }

    /// <summary>
    /// Updates last connected timestamp.
    /// </summary>
    public async Task UpdateLastConnectedAsync(string hwid)
    {
        try
        {
            var equipmentRepo = _unitOfWork.Repository<AuthorizedEquipment>();
            var equipment = (await equipmentRepo.FindAsync(e => e.HWID == hwid)).FirstOrDefault();
            
            if (equipment != null)
            {
                equipment.LastConnectedUtc = DateTime.UtcNow;
                await equipmentRepo.UpdateAsync(equipment);
                await _unitOfWork.SaveChangesAsync();

                Log.Debug("Updated last connected for HWID: {HWID}", hwid);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error updating last connected timestamp");
            // Don't throw - this is non-critical
        }
    }

    /// <summary>
    /// Gets equipment count vs license maximum.
    /// </summary>
    public async Task<(int authorized, int maximum)> GetEquipmentCountAsync()
    {
        try
        {
            var equipmentRepo = _unitOfWork.Repository<AuthorizedEquipment>();
            var activeCount = (await equipmentRepo.GetAllAsync())
                .Count(e => e.IsActive);
            
            var license = _licenseService.Current;
            var maximum = license.MaxHardwareIds;

            return (activeCount, maximum);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error getting equipment count");
            var license = _licenseService.Current;
            return (0, license.MaxHardwareIds);
        }
    }

    private static AuthorizedEquipmentDto MapToDto(AuthorizedEquipment equipment)
    {
        return new AuthorizedEquipmentDto
        {
            Id = equipment.Id,
            MachineName = equipment.MachineName,
            HWID = equipment.HWID,
            AuthorizedAtUtc = equipment.AuthorizedAtUtc,
            AssignedUserId = equipment.AssignedUserId,
            IsActive = equipment.IsActive,
            AdminNote = equipment.AdminNote,
            LastConnectedUtc = equipment.LastConnectedUtc
        };
    }
}
