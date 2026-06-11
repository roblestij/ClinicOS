using OS.Application.DTOs;
using OS.Domain.Entities;

namespace OS.Application.Interfaces;

/// <summary>
/// Servicio para gestión de Personal Autorizado.
/// Fuente oficial para creación de usuarios, credenciales, roles, permisos, autenticación, autorización, auditoría.
/// </summary>
public interface IAuthorizedPersonnelService
{
    /// <summary>
    /// Crea un nuevo registro de Personal Autorizado vinculado a un usuario existente.
    /// </summary>
    Task<Guid> CreateAuthorizedPersonnelAsync(CreateAuthorizedPersonnelDto dto);

    /// <summary>
    /// Actualiza un registro de Personal Autorizado.
    /// </summary>
    Task UpdateAuthorizedPersonnelAsync(Guid id, UpdateAuthorizedPersonnelDto dto);

    /// <summary>
    /// Activa un Personal Autorizado.
    /// </summary>
    Task ActivateAsync(Guid id, Guid activatedBy);

    /// <summary>
    /// Desactiva un Personal Autorizado.
    /// </summary>
    Task DeactivateAsync(Guid id, Guid deactivatedBy);

    /// <summary>
    /// Suspende un Personal Autorizado.
    /// </summary>
    Task SuspendAsync(Guid id, Guid suspendedBy);

    /// <summary>
    /// Obtiene un Personal Autorizado por ID.
    /// </summary>
    Task<AuthorizedPersonnelDto?> GetByIdAsync(Guid id);

    /// <summary>
    /// Obtiene un Personal Autorizado por ID de usuario.
    /// </summary>
    Task<AuthorizedPersonnelDto?> GetByUserIdAsync(Guid userId);

    /// <summary>
    /// Obtiene todo el Personal Autorizado.
    /// </summary>
    Task<List<AuthorizedPersonnelDto>> GetAllAsync();

    /// <summary>
    /// Valida que un usuario esté vinculado a Personal Autorizado.
    /// </summary>
    Task<bool> ValidateUserAuthorizationAsync(Guid userId);

    /// <summary>
    /// Indica si existe al menos un registro de Personal Autorizado en el sistema.
    /// </summary>
    Task<bool> AnyAsync();

    /// <summary>
    /// Configura automáticamente el Personal Autorizado después de activación/registro de administrador.
    /// </summary>
    Task ConfigureInitialPersonnelAsync(Guid adminUserId);
}

/// <summary>
/// DTO para creación de Personal Autorizado.
/// </summary>
public class CreateAuthorizedPersonnelDto
{
    public Guid UserId { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public DateTime HireDate { get; set; }
    public Guid? SpecialtyId { get; set; }
    public Guid? DoctorTitleId { get; set; }
    public Guid? ProfessionalLicenseId { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// DTO para actualización de Personal Autorizado.
/// </summary>
public class UpdateAuthorizedPersonnelDto
{
    public string EmployeeNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public Guid? SpecialtyId { get; set; }
    public Guid? DoctorTitleId { get; set; }
    public Guid? ProfessionalLicenseId { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// DTO de Personal Autorizado.
/// </summary>
public class AuthorizedPersonnelDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string EmployeeNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public DateTime HireDate { get; set; }
    public PersonnelStatus Status { get; set; }
    public Guid? SpecialtyId { get; set; }
    public string? SpecialtyName { get; set; }
    public Guid? DoctorTitleId { get; set; }
    public string? DoctorTitleName { get; set; }
    public Guid? ProfessionalLicenseId { get; set; }
    public string? ProfessionalLicenseNumber { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
