namespace OS.Domain.Entities;

/// <summary>
/// Facturación por consultorio.
/// Permite a caja ver por consultorio lo que debe cobrar.
/// </summary>
public class ConsultorioBilling
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// HWID del consultorio.
    /// </summary>
    public string HwidHash { get; set; } = string.Empty;
    
    /// <summary>
    /// Nombre del consultorio.
    /// </summary>
    public string ConsultorioName { get; set; } = string.Empty;
    
    /// <summary>
    /// ID de la orden asociada.
    /// </summary>
    public Guid OrderId { get; set; }
    
    /// <summary>
    /// Tipo de orden (Study, Prescription, Surgery, Consultation).
    /// </summary>
    public string OrderType { get; set; } = string.Empty;
    
    /// <summary>
    /// ID del servicio del catálogo.
    /// </summary>
    public Guid ServiceCatalogId { get; set; }
    
    /// <summary>
    /// Servicio del catálogo.
    /// </summary>
    public ServiceCatalog ServiceCatalog { get; set; } = null!;
    
    /// <summary>
    /// Cantidad.
    /// </summary>
    public decimal Quantity { get; set; } = 1;
    
    /// <summary>
    /// Precio unitario.
    /// </summary>
    public decimal UnitPrice { get; set; }
    
    /// <summary>
    /// Descuento aplicado.
    /// </summary>
    public decimal Discount { get; set; } = 0;
    
    /// <summary>
    /// Subtotal.
    /// </summary>
    public decimal Subtotal { get; set; }
    
    /// <summary>
    /// IVA.
    /// </summary>
    public decimal Tax { get; set; }
    
    /// <summary>
    /// Total.
    /// </summary>
    public decimal Total { get; set; }
    
    /// <summary>
    /// Estado de facturación (Pending, Billed, Paid, Cancelled).
    /// </summary>
    public string BillingStatus { get; set; } = "Pending";
    
    /// <summary>
    /// ID del paciente.
    /// </summary>
    public Guid? PatientId { get; set; }
    
    /// <summary>
    /// ID del médico.
    /// </summary>
    public Guid? DoctorId { get; set; }
    
    /// <summary>
    /// Timestamp de creación.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Timestamp de facturación.
    /// </summary>
    public DateTime? BilledAt { get; set; }
    
    /// <summary>
    /// Timestamp de pago.
    /// </summary>
    public DateTime? PaidAt { get; set; }
    
    /// <summary>
    /// Referencia a la sesión de caja.
    /// </summary>
    public Guid? CashRegisterSessionId { get; set; }

    /// <summary>
    /// Valida que el registro de facturación por consultorio cumpla los requisitos de negocio.
    /// </summary>
    public void ValidateForPersistence()
    {
        if (string.IsNullOrWhiteSpace(HwidHash))
            throw new InvalidOperationException("Consultorio billing must include a valid HWID.");

        if (string.IsNullOrWhiteSpace(ConsultorioName))
            throw new InvalidOperationException("Consultorio name is required.");

        if (OrderId == Guid.Empty)
            throw new InvalidOperationException("Consultorio billing must reference a valid order.");

        if (string.IsNullOrWhiteSpace(OrderType))
            throw new InvalidOperationException("Order type is required for consultorio billing.");

        var allowedOrderTypes = new[] { "Study", "Prescription", "Surgery", "Consultation" };
        if (!Array.Exists(allowedOrderTypes, t => t.Equals(OrderType, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Unsupported order type: {OrderType}. Valid types are Study, Prescription, Surgery, Consultation.");

        if (ServiceCatalogId == Guid.Empty)
            throw new InvalidOperationException("A service catalog item must be associated with a consultorio billing record.");

        if (Quantity <= 0)
            throw new InvalidOperationException("Billing quantity must be greater than zero.");

        if (UnitPrice <= 0)
            throw new InvalidOperationException("Billing unit price must be greater than zero.");

        if (Discount < 0)
            throw new InvalidOperationException("Billing discount cannot be negative.");

        if (PatientId == null || PatientId == Guid.Empty)
            throw new InvalidOperationException("A patient identifier is required for consultorio billing.");

        if (string.IsNullOrWhiteSpace(BillingStatus))
            throw new InvalidOperationException("A billing status is required.");

        var allowedStatuses = new[] { "Pending", "Billed", "Paid", "Cancelled" };
        if (!Array.Exists(allowedStatuses, s => s.Equals(BillingStatus, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Billing status '{BillingStatus}' is invalid.");

        if (BillingStatus.Equals("Paid", StringComparison.OrdinalIgnoreCase) && !PaidAt.HasValue)
            throw new InvalidOperationException("Paid billing records must include a paid timestamp.");
    }
}
