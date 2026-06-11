namespace OS.Domain.Entities;

/// <summary>
/// Registro detallado de acceso a módulos y datos del sistema.
/// Permite saber quién abrió, qué vio, y por cuánto tiempo.
/// </summary>
public class AccessAuditRecord
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// ID del usuario que accedió.
    /// </summary>
    public Guid UserId { get; set; }
    
    /// <summary>
    /// Nombre del usuario (capturado en el momento).
    /// </summary>
    public string UserName { get; set; } = string.Empty;
    
    /// <summary>
    /// HWID del equipo.
    /// </summary>
    public string HwidHash { get; set; } = string.Empty;
    
    /// <summary>
    /// Módulo al que se accedió.
    /// </summary>
    public string Module { get; set; } = string.Empty;
    
    /// <summary>
    /// Vista específica dentro del módulo.
    /// </summary>
    public string? ViewName { get; set; }
    
    /// <summary>
    /// Tipo de acceso (Read, Write, Admin, etc.)
    /// </summary>
    public string AccessType { get; set; } = string.Empty;
    
    /// <summary>
    /// Entidad específica que se visualizó (ej: Patient ID).
    /// </summary>
    public Guid? EntityId { get; set; }
    
    /// <summary>
    /// Tipo de entidad visualizada.
    /// </summary>
    public string? EntityType { get; set; }
    
    /// <summary>
    /// Timestamp de inicio del acceso.
    /// </summary>
    public DateTime AccessStartTime { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Timestamp de fin del acceso.
    /// </summary>
    public DateTime? AccessEndTime { get; set; }
    
    /// <summary>
    /// Duración del acceso en segundos.
    /// </summary>
    public int? DurationSeconds { get; set; }
    
    /// <summary>
    /// Dirección IP.
    /// </summary>
    public string? IpAddress { get; set; }
    
    /// <summary>
    /// Acciones realizadas durante el acceso (lista separada por comas).
    /// </summary>
    public string? ActionsPerformed { get; set; }
    
    /// <summary>
    /// Datos adicionales en formato JSON.
    /// </summary>
    public string? AdditionalData { get; set; }
    
    /// <summary>
    /// Referencia al registro de auditoría inmutable.
    /// </summary>
    public Guid? ImmutableAuditLogId { get; set; }
    
    /// <summary>
    /// Registro de auditoría inmutable relacionado.
    /// </summary>
    public ImmutableAuditLog? ImmutableAuditLog { get; set; }
}
