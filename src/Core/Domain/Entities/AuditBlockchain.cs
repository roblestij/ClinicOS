namespace OS.Domain.Entities;

/// <summary>
/// Entidad que mantiene la cadena de bloques de auditoría para garantizar inmutabilidad.
/// Cada bloque contiene el hash del bloque anterior, creando una cadena inmutable.
/// </summary>
public class AuditBlockchain
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// Número de secuencia del bloque en la cadena.
    /// </summary>
    public long BlockNumber { get; set; }
    
    /// <summary>
    /// Hash del bloque anterior.
    /// </summary>
    public string PreviousBlockHash { get; set; } = string.Empty;
    
    /// <summary>
    /// Hash del bloque actual.
    /// </summary>
    public string CurrentBlockHash { get; set; } = string.Empty;
    
    /// <summary>
    /// Timestamp de creación del bloque.
    /// </summary>
    public DateTime BlockTimestamp { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Lista de IDs de registros de auditoría en este bloque.
    /// </summary>
    public string AuditLogIds { get; set; } = string.Empty;
    
    /// <summary>
    /// Número de registros en este bloque.
    /// </summary>
    public int RecordCount { get; set; }
    
    /// <summary>
    /// Hash del merkle root de los registros en este bloque (para verificación eficiente).
    /// </summary>
    public string? MerkleRoot { get; set; }
    
    /// <summary>
    /// Firma digital del bloque (para verificación de autoridad).
    /// </summary>
    public string? DigitalSignature { get; set; }
    
    /// <summary>
    /// Indica si el bloque ha sido verificado.
    /// </summary>
    public bool IsVerified { get; set; }
    
    /// <summary>
    /// Timestamp de verificación.
    /// </summary>
    public DateTime? VerifiedAt { get; set; }
}
