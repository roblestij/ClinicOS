using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Configuración de módulo del sistema.
/// Permite la creación dinámica de módulos vinculados a especialidades.
/// </summary>
public class ModuleConfiguration : AggregateRoot
{
    /// <summary>
    /// Código único del módulo (ej: RECEPCION, MEDICINA_INTERNA, FARMACIA).
    /// </summary>
    public string ModuleCode { get; set; } = string.Empty;

    /// <summary>
    /// Nombre descriptivo del módulo.
    /// </summary>
    public string ModuleName { get; set; } = string.Empty;

    /// <summary>
    /// Descripción del módulo.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// ID de la especialidad asociada (opcional).
    /// Si está vinculado a una especialidad, solo se activa cuando esa especialidad existe.
    /// </summary>
    public Guid? SpecialtyId { get; set; }

    /// <summary>
    /// Indica si el módulo está activo.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Nivel de acceso requerido (1=Básico, 2=Intermedio, 3=Avanzado).
    /// </summary>
    public int AccessLevel { get; set; } = 1;

    /// <summary>
    /// Lista de permisos requeridos separados por coma.
    /// </summary>
    public string RequiredPermissions { get; set; } = string.Empty;

    /// <summary>
    /// Orden de visualización en la interfaz.
    /// </summary>
    public int DisplayOrder { get; set; } = 0;

    /// <summary>
    /// Icono del módulo (nombre del recurso).
    /// </summary>
    public string? IconName { get; set; }

    /// <summary>
    /// Ruta de navegación del módulo.
    /// </summary>
    public string? NavigationPath { get; set; }

    /// <summary>
    /// Especialidad asociada (navegación).
    /// </summary>
    public Specialty? Specialty { get; set; }

    /// <summary>
    /// Activa el módulo.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Desactiva el módulo.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Verifica si el módulo requiere un nivel de acceso específico.
    /// </summary>
    public bool RequiresAccessLevel(int level)
    {
        return AccessLevel >= level;
    }

    /// <summary>
    /// Verifica si el módulo tiene un permiso específico.
    /// </summary>
    public bool HasPermission(string permission)
    {
        if (string.IsNullOrWhiteSpace(RequiredPermissions))
            return true;

        var permissions = RequiredPermissions.Split(',', StringSplitOptions.RemoveEmptyEntries);
        return permissions.Contains(permission, StringComparer.OrdinalIgnoreCase);
    }
}
