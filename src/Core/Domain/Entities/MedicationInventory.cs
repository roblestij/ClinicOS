using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Inventario de medicamentos en farmacia.
/// Gestiona stock, vencimientos y alertas de reabastecimiento.
/// </summary>
public class MedicationInventory : AggregateRoot
{
    /// <summary>
    /// Código del medicamento.
    /// </summary>
    public string MedicationCode { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del medicamento.
    /// </summary>
    public string MedicationName { get; set; } = string.Empty;

    /// <summary>
    /// Descripción.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Concentración (ej: 500mg, 10mg/ml).
    /// </summary>
    public string Concentration { get; set; } = string.Empty;

    /// <summary>
    /// Forma farmacéutica (tableta, inyectable, jarabe, etc.).
    /// </summary>
    public string DosageForm { get; set; } = string.Empty;

    /// <summary>
    /// Cantidad actual en stock.
    /// </summary>
    public int CurrentStock { get; set; }

    /// <summary>
    /// Stock mínimo para alerta de reabastecimiento.
    /// </summary>
    public int MinStock { get; set; }

    /// <summary>
    /// Stock máximo.
    /// </summary>
    public int MaxStock { get; set; }

    /// <summary>
    /// Unidad de medida (unidades, ml, gramos).
    /// </summary>
    public string Unit { get; set; } = "unidades";

    /// <summary>
    /// Precio unitario.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Fecha de vencimiento del lote más próximo.
    /// </summary>
    public DateTime? NextExpirationDate { get; set; }

    /// <summary>
    /// Ubicación en almacén.
    /// </summary>
    public string? StorageLocation { get; set; }

    /// <summary>
    /// Indica si requiere refrigeración.
    /// </summary>
    public bool RequiresRefrigeration { get; set; }

    /// <summary>
    /// Indica si está activo.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Verifica si el stock está por debajo del mínimo.
    /// </summary>
    public bool IsLowStock => CurrentStock <= MinStock;

    /// <summary>
    /// Verifica si hay vencimiento próximo (30 días).
    /// </summary>
    public bool IsExpiringSoon => NextExpirationDate.HasValue && 
        NextExpirationDate.Value <= DateTime.UtcNow.AddDays(30);

    /// <summary>
    /// Verifica si está vencido.
    /// </summary>
    public bool IsExpired => NextExpirationDate.HasValue && 
        NextExpirationDate.Value < DateTime.UtcNow;

    /// <summary>
    /// Aumenta el stock.
    /// </summary>
    public void AddStock(int quantity, string? notes = null)
    {
        if (quantity <= 0)
            throw new ArgumentException("La cantidad debe ser mayor a cero.");

        CurrentStock += quantity;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Reduce el stock.
    /// </summary>
    public void RemoveStock(int quantity, string? notes = null)
    {
        if (quantity <= 0)
            throw new ArgumentException("La cantidad debe ser mayor a cero.");

        if (CurrentStock < quantity)
            throw new InvalidOperationException($"Stock insuficiente. Disponible: {CurrentStock}, Solicitado: {quantity}");

        CurrentStock -= quantity;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Actualiza el precio unitario.
    /// </summary>
    public void UpdatePrice(decimal newPrice, string reason)
    {
        if (newPrice < 0)
            throw new ArgumentException("El precio no puede ser negativo.");

        UnitPrice = newPrice;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Actualiza la fecha de vencimiento.
    /// </summary>
    public void UpdateExpirationDate(DateTime newExpirationDate)
    {
        NextExpirationDate = newExpirationDate;
        UpdatedAt = DateTime.UtcNow;
    }
}
