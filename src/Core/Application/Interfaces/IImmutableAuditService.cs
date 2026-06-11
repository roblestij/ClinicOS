using OS.Domain.Entities;

namespace OS.Application.Interfaces;

/// <summary>
/// Servicio de auditoría inmutable con hash SHA-256 para compliance LFPDPPP, NOM-024 y HIPAA.
/// </summary>
public interface IImmutableAuditService
{
    /// <summary>
    /// Registra un evento de auditoría inmutable.
    /// </summary>
    Task<Guid> LogEventAsync(ImmutableAuditLog auditLog);
    
    /// <summary>
    /// Registra un acceso al sistema.
    /// </summary>
    Task<Guid> LogAccessAsync(AccessAuditRecord accessRecord);
    
    /// <summary>
    /// Registra una impresión de documento.
    /// </summary>
    Task<Guid> LogPrintAsync(PrintAuditRecord printRecord);
    
    /// <summary>
    /// Finaliza un registro de acceso (calcula duración).
    /// </summary>
    Task EndAccessAsync(Guid accessRecordId);
    
    /// <summary>
    /// Obtiene el historial de auditoría por usuario.
    /// </summary>
    Task<IEnumerable<ImmutableAuditLog>> GetAuditHistoryByUserAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Obtiene el historial de auditoría por entidad.
    /// </summary>
    Task<IEnumerable<ImmutableAuditLog>> GetAuditHistoryByEntityAsync(Guid entityId, string entityType);
    
    /// <summary>
    /// Obtiene el historial de accesos por usuario.
    /// </summary>
    Task<IEnumerable<AccessAuditRecord>> GetAccessHistoryByUserAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Obtiene el historial de impresiones por usuario.
    /// </summary>
    Task<IEnumerable<PrintAuditRecord>> GetPrintHistoryByUserAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Verifica la integridad de la cadena de auditoría.
    /// </summary>
    Task<bool> VerifyAuditChainIntegrityAsync();
    
    /// <summary>
    /// Obtiene actividades sospechosas.
    /// </summary>
    Task<IEnumerable<ImmutableAuditLog>> GetSuspiciousActivitiesAsync(DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Marca un evento como sospechoso.
    /// </summary>
    Task MarkAsSuspiciousAsync(Guid auditLogId, string reason);
    
    /// <summary>
    /// Genera un reporte de auditoría para compliance.
    /// </summary>
    Task<string> GenerateComplianceReportAsync(DateTime startDate, DateTime endDate);
}
