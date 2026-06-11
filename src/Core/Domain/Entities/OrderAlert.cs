namespace OS.Domain.Entities;

/// <summary>
/// Alerta para órdenes desde módulos distintos (Estudios, Recetas, Cirugías).
/// Permite seguimiento de órdenes entre módulos.
/// </summary>
public class OrderAlert
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// Tipo de orden (Study, Prescription, Surgery).
    /// </summary>
    public string OrderType { get; set; } = string.Empty;
    
    /// <summary>
    /// ID de la orden.
    /// </summary>
    public Guid OrderId { get; set; }
    
    /// <summary>
    /// Módulo de origen de la orden.
    /// </summary>
    public string SourceModule { get; set; } = string.Empty;
    
    /// <summary>
    /// Módulo de destino de la orden.
    /// </summary>
    public string TargetModule { get; set; } = string.Empty;
    
    /// <summary>
    /// Estado de la alerta (Pending, Acknowledged, Completed, Cancelled).
    /// </summary>
    public string Status { get; set; } = "Pending";
    
    /// <summary>
    /// Prioridad de la alerta (Low, Medium, High, Urgent).
    /// </summary>
    public string Priority { get; set; } = "Medium";
    
    /// <summary>
    /// Mensaje de la alerta.
    /// </summary>
    public string Message { get; set; } = string.Empty;
    
    /// <summary>
    /// ID del usuario que creó la orden.
    /// </summary>
    public Guid CreatedByUserId { get; set; }
    
    /// <summary>
    /// Nombre del usuario que creó la orden.
    /// </summary>
    public string CreatedByUserName { get; set; } = string.Empty;
    
    /// <summary>
    /// ID del usuario asignado para procesar la orden.
    /// </summary>
    public Guid? AssignedToUserId { get; set; }
    
    /// <summary>
    /// Nombre del usuario asignado.
    /// </summary>
    public string? AssignedToUserName { get; set; }
    
    /// <summary>
    /// HWID del equipo donde se creó la orden.
    /// </summary>
    public string HwidHash { get; set; } = string.Empty;
    
    /// <summary>
    /// Timestamp de creación de la alerta.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Timestamp de reconocimiento de la alerta.
    /// </summary>
    public DateTime? AcknowledgedAt { get; set; }
    
    /// <summary>
    /// Timestamp de completado de la orden.
    /// </summary>
    public DateTime? CompletedAt { get; set; }
    
    /// <summary>
    /// Datos adicionales en formato JSON.
    /// </summary>
    public string? AdditionalData { get; set; }
    
    /// <summary>
    /// Etiquetas asociadas a la alerta.
    /// </summary>
    public ICollection<OrderTag> Tags { get; set; } = new List<OrderTag>();
    
    /// <summary>
    /// Flujo de trabajo asociado.
    /// </summary>
    public OrderWorkflow? Workflow { get; set; }
}
