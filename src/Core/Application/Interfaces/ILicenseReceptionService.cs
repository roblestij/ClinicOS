using OS.Domain.Entities;

namespace OS.Application.Interfaces;

/// <summary>
/// Servicio para recepción y solicitud de licencias desde el lado del cliente.
/// </summary>
public interface ILicenseReceptionService
{
    /// <summary>
    /// Crea una solicitud de licencia para el equipo actual.
    /// </summary>
    Task<LicenseRequest?> CreateLicenseRequestAsync(
        Guid adminRegistrationId,
        string hwidHash,
        string clinicName,
        string requesterName,
        string requesterEmail,
        string contactPhone,
        LicenseRequestSource source = LicenseRequestSource.LocalNetwork);

    /// <summary>
    /// Verifica si hay una licencia pendiente para el HWID actual.
    /// </summary>
    Task<LicenseRequest?> CheckPendingLicenseAsync(string hwidHash, Guid adminRegistrationId);

    /// <summary>
    /// Descarga e instala una licencia aprobada.
    /// </summary>
    Task<bool> ReceiveAndInstallLicenseAsync(Guid requestId, string licenseKeyContent);

    /// <summary>
    /// Envía una solicitud de licencia al administrador (LAN).
    /// </summary>
    Task<bool> SendRequestToAdminAsync(Guid requestId, string adminNetworkAddress);

    /// <summary>
    /// Obtiene el estado de una solicitud de licencia.
    /// </summary>
    Task<LicenseRequest?> GetRequestStatusAsync(Guid requestId);

    /// <summary>
    /// Cancela una solicitud de licencia pendiente.
    /// </summary>
    Task<bool> CancelRequestAsync(Guid requestId);
}
