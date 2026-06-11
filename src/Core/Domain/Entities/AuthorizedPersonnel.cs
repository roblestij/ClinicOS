using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Aggregate root canónico para Personal Autorizado.
/// Todo usuario del sistema debe estar vinculado a este modelo.
/// Consolida información de credenciales profesionales, especialidades, títulos, estatus, permisos y auditoría.
/// </summary>
public class AuthorizedPersonnel : AggregateRoot
{
    /// <summary>
    /// Obtiene o establece el ID del usuario vinculado.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Obtiene o establece el número de empleado.
    /// </summary>
    public string EmployeeNumber { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el departamento.
    /// </summary>
    public string Department { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el puesto/cargo.
    /// </summary>
    public string Position { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece la fecha de contratación.
    /// </summary>
    public DateTime HireDate { get; set; }

    /// <summary>
    /// Obtiene o establece el estado del personal.
    /// </summary>
    public PersonnelStatus Status { get; set; } = PersonnelStatus.Active;

    /// <summary>
    /// Obtiene o establece el ID de la especialidad médica (si aplica).
    /// </summary>
    public Guid? SpecialtyId { get; set; }

    /// <summary>
    /// Obtiene o establece el ID del título médico (si aplica).
    /// </summary>
    public Guid? DoctorTitleId { get; set; }

    /// <summary>
    /// Obtiene o establece el ID de la licencia profesional (si aplica).
    /// </summary>
    public Guid? ProfessionalLicenseId { get; set; }

    /// <summary>
    /// Obtiene o establece las notas adicionales.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Navegación al usuario vinculado.
    /// </summary>
    public User? User { get; set; }

    /// <summary>
    /// Navegación a la especialidad.
    /// </summary>
    public Specialty? Specialty { get; set; }

    /// <summary>
    /// Navegación al título médico.
    /// </summary>
    public DoctorTitle? DoctorTitle { get; set; }

    /// <summary>
    /// Navegación a la licencia profesional.
    /// </summary>
    public ProfessionalLicense? ProfessionalLicense { get; set; }

    /// <summary>
    /// Valida si el personal está activo.
    /// </summary>
    public bool IsActive => Status == PersonnelStatus.Active;

    /// <summary>
    /// Activa el personal.
    /// </summary>
    /// <param name="activatedBy">El ID del usuario que activó el personal.</param>
    public void Activate(Guid activatedBy)
    {
        Status = PersonnelStatus.Active;
        UpdatedBy = activatedBy;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Desactiva el personal.
    /// </summary>
    /// <param name="deactivatedBy">El ID del usuario que desactivó el personal.</param>
    public void Deactivate(Guid deactivatedBy)
    {
        Status = PersonnelStatus.Inactive;
        UpdatedBy = deactivatedBy;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Suspende el personal.
    /// </summary>
    /// <param name="suspendedBy">El ID del usuario que suspendió el personal.</param>
    public void Suspend(Guid suspendedBy)
    {
        Status = PersonnelStatus.Suspended;
        UpdatedBy = suspendedBy;
        UpdatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Estados del personal autorizado.
/// </summary>
public enum PersonnelStatus
{
    /// <summary>
    /// Estado desconocido.
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// Personal activo.
    /// </summary>
    Active = 0,

    /// <summary>
    /// Personal inactivo.
    /// </summary>
    Inactive = 1,

    /// <summary>
    /// Personal suspendido.
    /// </summary>
    Suspended = 2,

    /// <summary>
    /// Personal revocado.
    /// </summary>
    Revoked = 3
}
