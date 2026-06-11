namespace OS.Application.DTOs;

/// <summary>
/// DTO para registros de auditoría inmutable.
/// </summary>
public class AuditLogDto
{
    public Guid Id { get; set; }
    public string ContentHash { get; set; } = string.Empty;
    public string? PreviousHash { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public string? HwidHash { get; set; }
    public string Module { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string EventData { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public DateTime Timestamp { get; set; }
    public bool IsSuspicious { get; set; }
    public string? SuspiciousReason { get; set; }
}

/// <summary>
/// DTO para registros de acceso.
/// </summary>
public class AccessAuditRecordDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string HwidHash { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string? ViewName { get; set; }
    public string AccessType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? EntityType { get; set; }
    public DateTime AccessStartTime { get; set; }
    public DateTime? AccessEndTime { get; set; }
    public int? DurationSeconds { get; set; }
    public string? IpAddress { get; set; }
    public string? ActionsPerformed { get; set; }
}

/// <summary>
/// DTO para registros de impresión.
/// </summary>
public class PrintAuditRecordDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string HwidHash { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? EntityType { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public int Copies { get; set; }
    public DateTime PrintTimestamp { get; set; }
    public string? PrinterName { get; set; }
    public long? DocumentSizeBytes { get; set; }
    public string? DocumentFormat { get; set; }
    public string? Reason { get; set; }
}
