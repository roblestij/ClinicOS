namespace OS.Application.DTOs;

/// <summary>
/// DTO para alertas de orden.
/// </summary>
public class OrderAlertDto
{
    public Guid Id { get; set; }
    public string OrderType { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
    public string SourceModule { get; set; } = string.Empty;
    public string TargetModule { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string Priority { get; set; } = "Medium";
    public string Message { get; set; } = string.Empty;
    public Guid CreatedByUserId { get; set; }
    public string CreatedByUserName { get; set; } = string.Empty;
    public Guid? AssignedToUserId { get; set; }
    public string? AssignedToUserName { get; set; }
    public string HwidHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

/// <summary>
/// DTO para etiquetas de orden.
/// </summary>
public class OrderTagDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#3498DB";
    public string? Description { get; set; }
    public string TagType { get; set; } = "Custom";
    public Guid OrderAlertId { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public bool IsSystemTag { get; set; } = false;
}

/// <summary>
/// DTO para flujo de trabajo de orden.
/// </summary>
public class OrderWorkflowDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string OrderType { get; set; } = string.Empty;
    public string CurrentState { get; set; } = "Created";
    public string PossibleStates { get; set; } = string.Empty;
    public string AllowedTransitions { get; set; } = string.Empty;
    public Guid OrderAlertId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string StateHistory { get; set; } = string.Empty;
    public Guid StartedByUserId { get; set; }
    public string StartedByUserName { get; set; } = string.Empty;
}

/// <summary>
/// DTO para catálogo de servicios.
/// </summary>
public class ServiceCatalogDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ServiceType { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public string Currency { get; set; } = "MXN";
    public string HwidHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool RequiresAuthorization { get; set; } = false;
    public string Unit { get; set; } = "unit";
    public decimal TaxRate { get; set; } = 0.16m;
    public string? Category { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
}

/// <summary>
/// DTO para facturación por consultorio.
/// </summary>
public class ConsultorioBillingDto
{
    public Guid Id { get; set; }
    public string HwidHash { get; set; } = string.Empty;
    public string ConsultorioName { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
    public string OrderType { get; set; } = string.Empty;
    public Guid ServiceCatalogId { get; set; }
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; } = 0;
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public string BillingStatus { get; set; } = "Pending";
    public Guid? PatientId { get; set; }
    public Guid? DoctorId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? BilledAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public Guid? CashRegisterSessionId { get; set; }
}
