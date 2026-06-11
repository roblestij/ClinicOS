namespace OS.Domain.Entities;

/// <summary>
/// Catálogo de servicios e insumos por HWID.
/// Permite a caja ver por consultorio lo que debe cobrar.
/// </summary>
public class ServiceCatalog
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// Nombre del servicio o insumo.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Código del servicio.
    /// </summary>
    public string Code { get; set; } = string.Empty;
    
    /// <summary>
    /// Descripción del servicio.
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// Tipo de servicio (Medical, Lab, Imaging, Pharmacy, Surgery, Other).
    /// </summary>
    public string ServiceType { get; set; } = string.Empty;
    
    /// <summary>
    /// Precio base del servicio.
    /// </summary>
    public decimal BasePrice { get; set; }
    
    /// <summary>
    /// Moneda del precio.
    /// </summary>
    public string Currency { get; set; } = "MXN";
    
    /// <summary>
    /// HWID del consultorio donde aplica el servicio.
    /// </summary>
    public string HwidHash { get; set; } = string.Empty;
    
    /// <summary>
    /// Indica si el servicio está activo.
    /// </summary>
    public bool IsActive { get; set; } = true;
    
    /// <summary>
    /// Indica si el servicio requiere autorización.
    /// </summary>
    public bool RequiresAuthorization { get; set; } = false;
    
    /// <summary>
    /// Unidad de medida (unit, session, study, etc).
    /// </summary>
    public string Unit { get; set; } = "unit";
    
    /// <summary>
    /// IVA aplicable (porcentaje).
    /// </summary>
    public decimal TaxRate { get; set; } = 0.16m;
    
    /// <summary>
    /// Categoría del servicio.
    /// </summary>
    public string? Category { get; set; }
    
    /// <summary>
    /// Timestamp de creación.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Timestamp de última actualización.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
    
    /// <summary>
    /// ID del usuario que creó el servicio.
    /// </summary>
    public Guid CreatedByUserId { get; set; }
    
    /// <summary>
    /// Datos adicionales en formato JSON.
    /// </summary>
    public string? AdditionalData { get; set; }
}
