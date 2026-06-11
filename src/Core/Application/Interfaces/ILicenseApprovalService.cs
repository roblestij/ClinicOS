using OS.Domain.Entities;

namespace OS.Application.Interfaces;

/// <summary>
/// Servicio para aprobación y gestión de licencias por parte del administrador.
/// </summary>
public interface ILicenseApprovalService
{
    /// <summary>
    /// Obtiene todas las solicitudes de licencia pendientes para un administrador.
    /// </summary>
    Task<List<LicenseRequest>> GetPendingRequestsAsync(Guid adminRegistrationId);

    /// <summary>
    /// Aprueba una solicitud de licencia y genera la llave correspondiente.
    /// </summary>
    Task<LicenseDistribution?> ApproveRequestAsync(Guid requestId, Guid processedBy, string? reason = null);

    /// <summary>
    /// Deniega una solicitud de licencia.
    /// </summary>
    Task<bool> DenyRequestAsync(Guid requestId, Guid processedBy, string? reason = null);

    /// <summary>
    /// Revoca una licencia previamente distribuida.
    /// </summary>
    Task<bool> RevokeLicenseAsync(Guid distributionId, Guid processedBy, string reason);

    /// <summary>
    /// Obtiene todas las licencias distribuidas por un administrador.
    /// </summary>
    Task<List<LicenseDistribution>> GetDistributedLicensesAsync(Guid adminRegistrationId);

    /// <summary>
    /// Verifica si un administrador puede aprobar más licencias según su plan.
    /// </summary>
    Task<bool> CanApproveMoreLicensesAsync(Guid adminRegistrationId);

    /// <summary>
    /// Obtiene el conteo de licencias activas para un administrador.
    /// </summary>
    Task<int> GetActiveLicenseCountAsync(Guid adminRegistrationId);

    /// <summary>
    /// Renueva la licencia del administrador y actualiza todas las distribuciones activas.
    /// </summary>
    Task<bool> RenewAdminLicenseAsync(Guid adminRegistrationId, DateTime newPlanEndDate);

    /// <summary>
    /// Verifica si la licencia del administrador está por vencer (dentro de 7 días).
    /// </summary>
    Task<bool> IsLicenseExpiringSoonAsync(Guid adminRegistrationId);
}
