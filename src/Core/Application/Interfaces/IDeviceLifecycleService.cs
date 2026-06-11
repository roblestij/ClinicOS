using OS.Application.DTOs;
using OS.Domain.Enums;

namespace OS.Application.Interfaces;

/// <summary>
/// Servicio de gestión de ciclo de vida de dispositivos autorizados.
/// </summary>
public interface IDeviceLifecycleService
{
    /// <summary>
    /// Registra un nuevo dispositivo pendiente de autorización.
    /// </summary>
    Task<int> RegisterPendingDeviceAsync(string machineFingerprintHash, string computerName, string cpuId, string motherboardId);

    /// <summary>
    /// Autoriza un dispositivo pendiente.
    /// </summary>
    Task AuthorizeDeviceAsync(int hardwareBindingId, Guid authorizedByUserId, DateTime? gracePeriodStartUtc, DateTime? gracePeriodEndUtc, DateTime? licenseExpiryUtc, bool isAdminDevice);

    /// <summary>
    /// Deniega un dispositivo pendiente.
    /// </summary>
    Task DenyDeviceAsync(int hardwareBindingId, Guid deniedByUserId, string reason);

    /// <summary>
    /// Suspende un dispositivo activo.
    /// </summary>
    Task SuspendDeviceAsync(int hardwareBindingId, Guid suspendedByUserId, string reason);

    /// <summary>
    /// Revoca un dispositivo activo.
    /// </summary>
    Task RevokeDeviceAsync(int hardwareBindingId, Guid revokedByUserId, string reason);

    /// <summary>
    /// Reactiva un dispositivo suspendido.
    /// </summary>
    Task ReactivateDeviceAsync(int hardwareBindingId, Guid reactivatedByUserId, string reason);

    /// <summary>
    /// Obtiene un dispositivo por ID.
    /// </summary>
    Task<DeviceDto?> GetByIdAsync(int id);

    /// <summary>
    /// Obtiene un dispositivo por hash de HWID.
    /// </summary>
    Task<DeviceDto?> GetByHwidHashAsync(string hwidHash);

    /// <summary>
    /// Obtiene todos los dispositivos.
    /// </summary>
    Task<List<DeviceDto>> GetAllAsync();

    /// <summary>
    /// Obtiene dispositivos pendientes de autorización.
    /// </summary>
    Task<List<DeviceDto>> GetPendingDevicesAsync();

    /// <summary>
    /// Obtiene dispositivos activos.
    /// </summary>
    Task<List<DeviceDto>> GetActiveDevicesAsync();

    /// <summary>
    /// Valida si se puede autorizar un nuevo dispositivo según el límite de la licencia.
    /// </summary>
    Task<DeviceAuthorizationResult> ValidateDeviceAuthorizationAsync(int maxHardwareIds);

    /// <summary>
    /// Genera un archivo de activación para un dispositivo autorizado.
    /// </summary>
    Task<byte[]> GenerateActivationFileAsync(int hardwareBindingId);

    /// <summary>
    /// Valida y activa un dispositivo usando un archivo de activación.
    /// </summary>
    Task<bool> ActivateWithFileAsync(byte[] activationFile);
}

/// <summary>
/// DTO de dispositivo.
/// </summary>
public class DeviceDto
{
    public int Id { get; set; }
    public string MachineFingerprintHash { get; set; } = string.Empty;
    public string? ComputerName { get; set; }
    public string? CpuId { get; set; }
    public string? MotherboardId { get; set; }
    public DateTime FirstSeenUtc { get; set; }
    public DateTime? LastSeenUtc { get; set; }
    public DeviceStatus Status { get; set; }
    public Guid? AuthorizedByUserId { get; set; }
    public string? AuthorizedByUsername { get; set; }
    public DateTime? AuthorizedAtUtc { get; set; }
    public DateTime? GracePeriodStartUtc { get; set; }
    public DateTime? GracePeriodEndUtc { get; set; }
    public DateTime? LicenseExpiryUtc { get; set; }
    public bool IsAdminDevice { get; set; }
}

/// <summary>
/// Resultado de validación de autorización de dispositivo.
/// </summary>
public class DeviceAuthorizationResult
{
    public bool IsAuthorized { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int CurrentDeviceCount { get; set; }
    public int MaxDeviceLimit { get; set; }
}
