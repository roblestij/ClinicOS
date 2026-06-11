using Microsoft.EntityFrameworkCore;
using OS.Application.DTOs;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Infrastructure.Data;
using Serilog;
using HardwareBinding = OS.Infrastructure.Data.HardwareBinding;

namespace OS.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de gestión de ciclo de vida de dispositivos autorizados.
/// </summary>
public class DeviceLifecycleService : IDeviceLifecycleService
{
    private readonly LicenseDbContext _licenseDbContext;
    private readonly IAuditService _auditService;

    public DeviceLifecycleService(LicenseDbContext licenseDbContext, IAuditService auditService)
    {
        _licenseDbContext = licenseDbContext ?? throw new ArgumentNullException(nameof(licenseDbContext));
        _auditService = auditService;
    }

    public async Task<int> RegisterPendingDeviceAsync(string machineFingerprintHash, string computerName, string cpuId, string motherboardId)
    {
        var existing = await _licenseDbContext.HardwareBindings
            .FirstOrDefaultAsync(hb => hb.MachineFingerprintHash == machineFingerprintHash);

        if (existing != null)
        {
            existing.LastSeenUtc = DateTime.UtcNow;
            await _licenseDbContext.SaveChangesAsync();
            return existing.Id;
        }

        var binding = new HardwareBinding
        {
            MachineFingerprintHash = machineFingerprintHash,
            ComputerName = computerName,
            CpuId = cpuId,
            MotherboardId = motherboardId,
            FirstSeenUtc = DateTime.UtcNow,
            LastSeenUtc = DateTime.UtcNow,
            Status = DeviceStatus.Pending
        };

        _licenseDbContext.HardwareBindings.Add(binding);
        await _licenseDbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "DEVICE_LIFECYCLE",
            "REGISTER_PENDING",
            $"Dispositivo pendiente registrado: {binding.Id}, HWID: {machineFingerprintHash}",
            binding.Id);

        return binding.Id;
    }

    public async Task AuthorizeDeviceAsync(int hardwareBindingId, Guid authorizedByUserId, DateTime? gracePeriodStartUtc, DateTime? gracePeriodEndUtc, DateTime? licenseExpiryUtc, bool isAdminDevice)
    {
        var binding = await _licenseDbContext.HardwareBindings.FindAsync(hardwareBindingId);
        if (binding == null)
            throw new InvalidOperationException($"HardwareBinding con ID {hardwareBindingId} no encontrado.");

        var previousStatus = binding.Status;
        binding.Status = DeviceStatus.Active;
        binding.AuthorizedByUserId = authorizedByUserId;
        binding.AuthorizedAtUtc = DateTime.UtcNow;
        binding.GracePeriodStartUtc = gracePeriodStartUtc;
        binding.GracePeriodEndUtc = gracePeriodEndUtc;
        binding.LicenseExpiryUtc = licenseExpiryUtc;
        binding.IsAdminDevice = isAdminDevice;

        await _licenseDbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "DEVICE_LIFECYCLE",
            "AUTHORIZE",
            $"Dispositivo autorizado: {hardwareBindingId}, por: {authorizedByUserId}, AdminDevice: {isAdminDevice}",
            hardwareBindingId);

        await RecordDeviceHistoryAsync(hardwareBindingId, previousStatus, DeviceStatus.Active, authorizedByUserId, "Autorización de dispositivo");
    }

    public async Task DenyDeviceAsync(int hardwareBindingId, Guid deniedByUserId, string reason)
    {
        var binding = await _licenseDbContext.HardwareBindings.FindAsync(hardwareBindingId);
        if (binding == null)
            throw new InvalidOperationException($"HardwareBinding con ID {hardwareBindingId} no encontrado.");

        var previousStatus = binding.Status;
        binding.Status = DeviceStatus.Revoked;

        await _licenseDbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "DEVICE_LIFECYCLE",
            "DENY",
            $"Dispositivo denegado: {hardwareBindingId}, por: {deniedByUserId}, razón: {reason}",
            hardwareBindingId);

        await RecordDeviceHistoryAsync(hardwareBindingId, previousStatus, DeviceStatus.Revoked, deniedByUserId, reason);
    }

    public async Task SuspendDeviceAsync(int hardwareBindingId, Guid suspendedByUserId, string reason)
    {
        var binding = await _licenseDbContext.HardwareBindings.FindAsync(hardwareBindingId);
        if (binding == null)
            throw new InvalidOperationException($"HardwareBinding con ID {hardwareBindingId} no encontrado.");

        var previousStatus = binding.Status;
        binding.Status = DeviceStatus.Suspended;

        await _licenseDbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "DEVICE_LIFECYCLE",
            "SUSPEND",
            $"Dispositivo suspendido: {hardwareBindingId}, por: {suspendedByUserId}, razón: {reason}",
            hardwareBindingId);

        await RecordDeviceHistoryAsync(hardwareBindingId, previousStatus, DeviceStatus.Suspended, suspendedByUserId, reason);
    }

    public async Task RevokeDeviceAsync(int hardwareBindingId, Guid revokedByUserId, string reason)
    {
        var binding = await _licenseDbContext.HardwareBindings.FindAsync(hardwareBindingId);
        if (binding == null)
            throw new InvalidOperationException($"HardwareBinding con ID {hardwareBindingId} no encontrado.");

        var previousStatus = binding.Status;
        binding.Status = DeviceStatus.Revoked;

        await _licenseDbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "DEVICE_LIFECYCLE",
            "REVOKE",
            $"Dispositivo revocado: {hardwareBindingId}, por: {revokedByUserId}, razón: {reason}",
            hardwareBindingId);

        await RecordDeviceHistoryAsync(hardwareBindingId, previousStatus, DeviceStatus.Revoked, revokedByUserId, reason);
    }

    public async Task ReactivateDeviceAsync(int hardwareBindingId, Guid reactivatedByUserId, string reason)
    {
        var binding = await _licenseDbContext.HardwareBindings.FindAsync(hardwareBindingId);
        if (binding == null)
            throw new InvalidOperationException($"HardwareBinding con ID {hardwareBindingId} no encontrado.");

        var previousStatus = binding.Status;
        binding.Status = DeviceStatus.Active;

        await _licenseDbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "DEVICE_LIFECYCLE",
            "REACTIVATE",
            $"Dispositivo reactivado: {hardwareBindingId}, por: {reactivatedByUserId}, razón: {reason}",
            hardwareBindingId);

        await RecordDeviceHistoryAsync(hardwareBindingId, previousStatus, DeviceStatus.Active, reactivatedByUserId, reason);
    }

    public async Task<DeviceDto?> GetByIdAsync(int id)
    {
        var binding = await _licenseDbContext.HardwareBindings
            .FirstOrDefaultAsync(hb => hb.Id == id);

        if (binding == null)
            return null;

        return MapToDto(binding);
    }

    public async Task<DeviceDto?> GetByHwidHashAsync(string hwidHash)
    {
        var binding = await _licenseDbContext.HardwareBindings
            .FirstOrDefaultAsync(hb => hb.MachineFingerprintHash == hwidHash);

        if (binding == null)
            return null;

        return MapToDto(binding);
    }

    public async Task<List<DeviceDto>> GetAllAsync()
    {
        var bindings = await _licenseDbContext.HardwareBindings.ToListAsync();
        return bindings.Select(MapToDto).ToList();
    }

    public async Task<List<DeviceDto>> GetPendingDevicesAsync()
    {
        var bindings = await _licenseDbContext.HardwareBindings
            .Where(hb => hb.Status == DeviceStatus.Pending)
            .ToListAsync();

        return bindings.Select(MapToDto).ToList();
    }

    public async Task<List<DeviceDto>> GetActiveDevicesAsync()
    {
        var bindings = await _licenseDbContext.HardwareBindings
            .Where(hb => hb.Status == DeviceStatus.Active)
            .ToListAsync();

        return bindings.Select(MapToDto).ToList();
    }

    public async Task<DeviceAuthorizationResult> ValidateDeviceAuthorizationAsync(int maxHardwareIds)
    {
        var currentDeviceCount = await _licenseDbContext.HardwareBindings
            .Select(hb => hb.MachineFingerprintHash)
            .Distinct()
            .CountAsync();

        var result = new DeviceAuthorizationResult
        {
            CurrentDeviceCount = currentDeviceCount,
            MaxDeviceLimit = maxHardwareIds,
            IsAuthorized = currentDeviceCount < maxHardwareIds
        };

        if (!result.IsAuthorized)
        {
            result.Reason = $"Límite de dispositivos alcanzado: {currentDeviceCount}/{maxHardwareIds}";
            Log.Warning("Límite de dispositivos alcanzado: {Current}/{Max}", currentDeviceCount, maxHardwareIds);
        }

        return result;
    }

    public async Task<byte[]> GenerateActivationFileAsync(int hardwareBindingId)
    {
        var binding = await _licenseDbContext.HardwareBindings.FindAsync(hardwareBindingId);
        if (binding == null)
            throw new InvalidOperationException($"HardwareBinding con ID {hardwareBindingId} no encontrado.");

        if (binding.Status != DeviceStatus.Active)
            throw new InvalidOperationException($"El dispositivo debe estar activo para generar archivo de activación. Estado actual: {binding.Status}");

        var activationData = new
        {
            HwidHash = binding.MachineFingerprintHash,
            ComputerName = binding.ComputerName,
            AuthorizedAtUtc = binding.AuthorizedAtUtc,
            GracePeriodStartUtc = binding.GracePeriodStartUtc,
            GracePeriodEndUtc = binding.GracePeriodEndUtc,
            LicenseExpiryUtc = binding.LicenseExpiryUtc,
            IsAdminDevice = binding.IsAdminDevice,
            GeneratedAtUtc = DateTime.UtcNow
        };

        var json = System.Text.Json.JsonSerializer.Serialize(activationData);
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);

        await _auditService.LogInfoAsync(
            "DEVICE_LIFECYCLE",
            "GENERATE_ACTIVATION_FILE",
            $"Archivo de activación generado para dispositivo: {hardwareBindingId}",
            hardwareBindingId);

        return bytes;
    }

    public async Task<bool> ActivateWithFileAsync(byte[] activationFile)
    {
        try
        {
            var json = System.Text.Encoding.UTF8.GetString(activationFile);
            var activationData = System.Text.Json.JsonSerializer.Deserialize<ActivationData>(json);

            if (activationData == null)
                return false;

            var binding = await _licenseDbContext.HardwareBindings
                .FirstOrDefaultAsync(hb => hb.MachineFingerprintHash == activationData.HwidHash);

            if (binding == null)
                return false;

            if (binding.Status == DeviceStatus.Active)
                return true;

            binding.Status = DeviceStatus.Active;
            binding.AuthorizedAtUtc = activationData.AuthorizedAtUtc;
            binding.GracePeriodStartUtc = activationData.GracePeriodStartUtc;
            binding.GracePeriodEndUtc = activationData.GracePeriodEndUtc;
            binding.LicenseExpiryUtc = activationData.LicenseExpiryUtc;
            binding.IsAdminDevice = activationData.IsAdminDevice;
            binding.LastSeenUtc = DateTime.UtcNow;

            await _licenseDbContext.SaveChangesAsync();

            await _auditService.LogInfoAsync(
                "DEVICE_LIFECYCLE",
                "ACTIVATE_WITH_FILE",
                $"Dispositivo activado con archivo: {binding.Id}",
                binding.Id);

            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al activar dispositivo con archivo");
            return false;
        }
    }

    private async Task RecordDeviceHistoryAsync(int hardwareBindingId, DeviceStatus previousStatus, DeviceStatus newStatus, Guid changedByUserId, string? reason)
    {
        var history = new DeviceHistory
        {
            HardwareBindingId = hardwareBindingId,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            ChangedByUserId = changedByUserId,
            Reason = reason,
            ChangedAtUtc = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = changedByUserId
        };

        _licenseDbContext.DeviceHistories.Add(history);
        await _licenseDbContext.SaveChangesAsync();
    }

    private static DeviceDto MapToDto(HardwareBinding binding)
    {
        return new DeviceDto
        {
            Id = binding.Id,
            MachineFingerprintHash = binding.MachineFingerprintHash,
            ComputerName = binding.ComputerName,
            CpuId = binding.CpuId,
            MotherboardId = binding.MotherboardId,
            FirstSeenUtc = binding.FirstSeenUtc,
            LastSeenUtc = binding.LastSeenUtc,
            Status = binding.Status,
            AuthorizedByUserId = binding.AuthorizedByUserId,
            AuthorizedByUsername = null,
            AuthorizedAtUtc = binding.AuthorizedAtUtc,
            GracePeriodStartUtc = binding.GracePeriodStartUtc,
            GracePeriodEndUtc = binding.GracePeriodEndUtc,
            LicenseExpiryUtc = binding.LicenseExpiryUtc,
            IsAdminDevice = binding.IsAdminDevice
        };
    }

    private class ActivationData
    {
        public string HwidHash { get; set; } = string.Empty;
        public string? ComputerName { get; set; }
        public DateTime? AuthorizedAtUtc { get; set; }
        public DateTime? GracePeriodStartUtc { get; set; }
        public DateTime? GracePeriodEndUtc { get; set; }
        public DateTime? LicenseExpiryUtc { get; set; }
        public bool IsAdminDevice { get; set; }
        public DateTime GeneratedAtUtc { get; set; }
    }
}
