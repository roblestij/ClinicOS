using OS.Domain.Common;
using OS.Domain.Enums;

namespace OS.Domain.Entities;

/// <summary>
/// Representa la licencia profesional de un miembro del personal autorizado.
/// </summary>
public class ProfessionalLicense : AggregateRoot
{
    /// <summary>
    /// Obtiene o establece el número de licencia profesional.
    /// </summary>
    public string LicenseNumber { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece la autoridad emisora de la licencia.
    /// </summary>
    public string IssuingAuthority { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece la fecha de emisión de la licencia.
    /// </summary>
    public DateTime IssuedDate { get; set; }

    /// <summary>
    /// Obtiene o establece la fecha de expiración de la licencia (null si no expira).
    /// </summary>
    public DateTime? ExpiryDate { get; set; }

    /// <summary>
    /// Obtiene o establece la especialidad de la licencia.
    /// </summary>
    public string Specialty { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el estado de la licencia.
    /// </summary>
    public ProfessionalLicenseStatus Status { get; set; } = ProfessionalLicenseStatus.Active;

    /// <summary>
    /// Obtiene o establece el ID del usuario vinculado a esta licencia.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Navegación al usuario vinculado.
    /// </summary>
    public User? User { get; set; }

    /// <summary>
    /// Valida si la licencia está vigente.
    /// </summary>
    public bool IsValid => Status == ProfessionalLicenseStatus.Active && 
                           (!ExpiryDate.HasValue || ExpiryDate.Value >= DateTime.UtcNow);

    /// <summary>
    /// Valida si la licencia está expirada.
    /// </summary>
    public bool IsExpired => ExpiryDate.HasValue && ExpiryDate.Value < DateTime.UtcNow;

    /// <summary>
    /// Revoca la licencia.
    /// </summary>
    /// <param name="revokedBy">El ID del usuario que revocó la licencia.</param>
    public void Revoke(Guid revokedBy)
    {
        Status = ProfessionalLicenseStatus.Revoked;
        UpdatedBy = revokedBy;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Renueva la licencia.
    /// </summary>
    /// <param name="newExpiryDate">La nueva fecha de expiración.</param>
    /// <param name="renewedBy">El ID del usuario que renovó la licencia.</param>
    public void Renew(DateTime? newExpiryDate, Guid renewedBy)
    {
        ExpiryDate = newExpiryDate;
        Status = ProfessionalLicenseStatus.Active;
        UpdatedBy = renewedBy;
        UpdatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Estados de licencia profesional.
/// </summary>
public enum ProfessionalLicenseStatus
{
    /// <summary>
    /// Estado desconocido.
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// Licencia activa.
    /// </summary>
    Active = 0,

    /// <summary>
    /// Licencia expirada.
    /// </summary>
    Expired = 1,

    /// <summary>
    /// Licencia revocada.
    /// </summary>
    Revoked = 2,

    /// <summary>
    /// Licencia suspendida.
    /// </summary>
    Suspended = 3
}
