using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OS.Domain.Entities;

/// <summary>
/// Registro de auditoría inmutable con hash SHA-256 para compliance LFPDPPP, NOM-024 y HIPAA.
/// Una vez creado, este registro no puede ser modificado ni eliminado.
/// </summary>
public class ImmutableAuditLog
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// Hash SHA-256 del contenido del registro para garantizar inmutabilidad.
    /// </summary>
    public string ContentHash { get; set; } = string.Empty;
    
    /// <summary>
    /// Hash del registro anterior en la cadena de auditoría (blockchain-like).
    /// </summary>
    public string? PreviousHash { get; set; }
    
    /// <summary>
    /// Tipo de acción auditada (Access, Print, DataChange, etc.)
    /// </summary>
    public string ActionType { get; set; } = string.Empty;
    
    /// <summary>
    /// ID del usuario que realizó la acción.
    /// </summary>
    public Guid? UserId { get; set; }
    
    /// <summary>
    /// Nombre del usuario (capturado en el momento del evento).
    /// </summary>
    public string? UserName { get; set; }
    
    /// <summary>
    /// HWID del equipo desde donde se realizó la acción.
    /// </summary>
    public string? HwidHash { get; set; }
    
    /// <summary>
    /// Módulo donde ocurrió la acción.
    /// </summary>
    public string Module { get; set; } = string.Empty;
    
    /// <summary>
    /// Entidad afectada por la acción (ej: Patient, Prescription, etc.)
    /// </summary>
    public string? EntityType { get; set; }
    
    /// <summary>
    /// ID de la entidad afectada.
    /// </summary>
    public Guid? EntityId { get; set; }
    
    /// <summary>
    /// Datos del evento en formato JSON.
    /// </summary>
    public string EventData { get; set; } = string.Empty;
    
    /// <summary>
    /// Dirección IP desde donde se realizó la acción.
    /// </summary>
    public string? IpAddress { get; set; }
    
    /// <summary>
    /// Timestamp del evento.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Indica si el evento fue marcado como sospechoso.
    /// </summary>
    public bool IsSuspicious { get; set; }
    
    /// <summary>
    /// Razón por la que se marcó como sospechoso.
    /// </summary>
    public string? SuspiciousReason { get; set; }
    
    /// <summary>
    /// Calcula el hash SHA-256 del contenido del registro.
    /// </summary>
    public string CalculateHash()
    {
        var data = new
        {
            Id,
            ActionType,
            UserId,
            UserName,
            HwidHash,
            Module,
            EntityType,
            EntityId,
            EventData,
            IpAddress,
            Timestamp,
            PreviousHash
        };
        
        var json = JsonSerializer.Serialize(data);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(bytes);
    }
    
    /// <summary>
    /// Verifica si el hash actual coincide con el hash calculado.
    /// </summary>
    public bool VerifyIntegrity()
    {
        return ContentHash == CalculateHash();
    }
}
