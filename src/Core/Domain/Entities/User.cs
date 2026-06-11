using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Representa un usuario en el sistema con información de autenticación y autorización.
/// </summary>
public class User : AggregateRoot
{
    /// <summary>
    /// Obtiene o establece el nombre de usuario.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el nombre completo del usuario.
    /// </summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el correo electrónico del usuario.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el hash de contraseña del usuario.
    /// Solo debe establecerse mediante métodos seguros de hash de contraseña.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el rol asignado al usuario (ej: "Admin", "Doctor", "Staff").
    /// </summary>
    public string Role { get; set; } = "User";

    /// <summary>
    /// Obtiene o establece la fecha y hora del último inicio de sesión del usuario.
    /// </summary>
    public DateTime? LastLogin { get; set; }

    /// <summary>
    /// Obtiene o establece un valor que indica si la cuenta de usuario está activa.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Obtiene o establece la lista de permisos otorgados al usuario.
    /// </summary>
    public List<string> Permissions { get; set; } = new();

    /// <summary>
    /// Obtiene o establece el ID de la especialidad médica del usuario (si aplica).
    /// </summary>
    public Guid? SpecialtyId { get; set; }

    /// <summary>
    /// Obtiene o establece el ID del título médico del usuario (si aplica).
    /// </summary>
    public Guid? DoctorTitleId { get; set; }

    /// <summary>
    /// Obtiene o establece el ID de la licencia profesional del usuario (si aplica).
    /// </summary>
    public Guid? ProfessionalLicenseId { get; set; }

    /// <summary>
    /// Navegación para especialidades creadas por este usuario.
    /// </summary>
    public ICollection<Specialty> CreatedSpecialties { get; } = new List<Specialty>();

    /// <summary>
    /// Navegación para especialidades actualizadas por este usuario.
    /// </summary>
    public ICollection<Specialty> UpdatedSpecialties { get; } = new List<Specialty>();

    /// <summary>
    /// Navegación para títulos médicos creados por este usuario.
    /// </summary>
    public ICollection<DoctorTitle> CreatedDoctorTitles { get; } = new List<DoctorTitle>();

    /// <summary>
    /// Registra la hora del último inicio de sesión del usuario.
    /// </summary>
    public void RecordLogin()
    {
        LastLogin = DateTime.UtcNow;
    }

    /// <summary>
    /// Desactiva la cuenta de usuario.
    /// </summary>
    /// <param name="deactivatedBy">El ID del usuario que desactivó esta cuenta.</param>
    public void Deactivate(Guid deactivatedBy)
    {
        IsActive = false;
        UpdatedBy = deactivatedBy;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Reactiva una cuenta de usuario desactivada.
    /// </summary>
    /// <param name="reactivatedBy">El ID del usuario que reactivó esta cuenta.</param>
    public void Reactivate(Guid reactivatedBy)
    {
        IsActive = true;
        UpdatedBy = reactivatedBy;
        UpdatedAt = DateTime.UtcNow;
    }
}
