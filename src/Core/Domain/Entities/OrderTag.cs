namespace OS.Domain.Entities;

/// <summary>
/// Etiqueta para clasificar y marcar órdenes.
/// Permite categorización y seguimiento.
/// </summary>
public class OrderTag
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// Nombre de la etiqueta.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Color de la etiqueta (hex).
    /// </summary>
    public string Color { get; set; } = "#3498DB";
    
    /// <summary>
    /// Descripción de la etiqueta.
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// Tipo de etiqueta (Priority, Status, Category, Custom).
    /// </summary>
    public string TagType { get; set; } = "Custom";
    
    /// <summary>
    /// ID de la alerta asociada.
    /// </summary>
    public Guid OrderAlertId { get; set; }
    
    /// <summary>
    /// Alerta asociada.
    /// </summary>
    public OrderAlert OrderAlert { get; set; } = null!;
    
    /// <summary>
    /// Timestamp de creación.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// ID del usuario que creó la etiqueta.
    /// </summary>
    public Guid CreatedByUserId { get; set; }
    
    /// <summary>
    /// Indica si la etiqueta es del sistema (no editable por usuarios).
    /// </summary>
    public bool IsSystemTag { get; set; } = false;
}
