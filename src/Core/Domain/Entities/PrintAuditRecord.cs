namespace OS.Domain.Entities;

/// <summary>
/// Registro de impresiones realizadas en el sistema.
/// Permite auditoría de documentos físicos generados.
/// </summary>
public class PrintAuditRecord
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// ID del usuario que imprimió.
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
    /// Módulo desde donde se imprimió.
    /// </summary>
    public string Module { get; set; } = string.Empty;
    
    /// <summary>
    /// Tipo de documento impreso.
    /// </summary>
    public string DocumentType { get; set; } = string.Empty;
    
    /// <summary>
    /// ID de la entidad relacionada (ej: Patient ID, Prescription ID).
    /// </summary>
    public Guid? EntityId { get; set; }
    
    /// <summary>
    /// Tipo de entidad relacionada.
    /// </summary>
    public string? EntityType { get; set; }
    
    /// <summary>
    /// Nombre del documento impreso.
    /// </summary>
    public string DocumentName { get; set; } = string.Empty;
    
    /// <summary>
    /// Número de copias impresas.
    /// </summary>
    public int Copies { get; set; } = 1;
    
    /// <summary>
    /// Timestamp de la impresión.
    /// </summary>
    public DateTime PrintTimestamp { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Nombre de la impresora utilizada.
    /// </summary>
    public string? PrinterName { get; set; }
    
    /// <summary>
    /// Tamaño del documento en bytes.
    /// </summary>
    public long? DocumentSizeBytes { get; set; }
    
    /// <summary>
    /// Formato del documento (PDF, etc.)
    /// </summary>
    public string? DocumentFormat { get; set; }
    
    /// <summary>
    /// Razón de la impresión (opcional).
    /// </summary>
    public string? Reason { get; set; }
    
    /// <summary>
    /// Referencia al registro de auditoría inmutable.
    /// </summary>
    public Guid? ImmutableAuditLogId { get; set; }
    
    /// <summary>
    /// Registro de auditoría inmutable relacionado.
    /// </summary>
    public ImmutableAuditLog? ImmutableAuditLog { get; set; }
}
