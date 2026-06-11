namespace OS.Domain.Entities;

/// <summary>
/// Flujo de trabajo para órdenes entre módulos.
/// Define el ciclo de vida de una orden.
/// </summary>
public class OrderWorkflow
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// Nombre del flujo de trabajo.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Descripción del flujo de trabajo.
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// Tipo de orden (Study, Prescription, Surgery).
    /// </summary>
    public string OrderType { get; set; } = string.Empty;
    
    /// <summary>
    /// Estado actual del flujo.
    /// </summary>
    public string CurrentState { get; set; } = "Created";
    
    /// <summary>
    /// Estados posibles del flujo (JSON).
    /// </summary>
    public string PossibleStates { get; set; } = string.Empty;
    
    /// <summary>
    /// Transiciones permitidas entre estados (JSON).
    /// </summary>
    public string AllowedTransitions { get; set; } = string.Empty;
    
    /// <summary>
    /// ID de la alerta asociada.
    /// </summary>
    public Guid OrderAlertId { get; set; }
    
    /// <summary>
    /// Alerta asociada.
    /// </summary>
    public OrderAlert OrderAlert { get; set; } = null!;
    
    /// <summary>
    /// Timestamp de inicio del flujo.
    /// </summary>
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Timestamp de finalización del flujo.
    /// </summary>
    public DateTime? CompletedAt { get; set; }
    
    /// <summary>
    /// Historial de cambios de estado (JSON).
    /// </summary>
    public string StateHistory { get; set; } = string.Empty;
    
    /// <summary>
    /// ID del usuario que inició el flujo.
    /// </summary>
    public Guid StartedByUserId { get; set; }
    
    /// <summary>
    /// Nombre del usuario que inició el flujo.
    /// </summary>
    public string StartedByUserName { get; set; } = string.Empty;
}
