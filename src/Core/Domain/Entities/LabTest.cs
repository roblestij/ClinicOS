using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Prueba de laboratorio.
/// Define tipos de análisis disponibles en el laboratorio.
/// </summary>
public class LabTest : AggregateRoot
{
    /// <summary>
    /// Código de la prueba.
    /// </summary>
    public string TestCode { get; set; } = string.Empty;

    /// <summary>
    /// Nombre de la prueba.
    /// </summary>
    public string TestName { get; set; } = string.Empty;

    /// <summary>
    /// Descripción.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Categoría (HEMATOLOGY, BIOCHEMISTRY, MICROBIOLOGY, IMMUNOLOGY).
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Precio de la prueba.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Tiempo estimado de procesamiento en horas.
    /// </summary>
    public int ProcessingTimeHours { get; set; }

    /// <summary>
    /// Requiere ayuno.
    /// </summary>
    public bool RequiresFasting { get; set; }

    /// <summary>
    /// Instrucciones de preparación.
    /// </summary>
    public string? PreparationInstructions { get; set; }

    /// <summary>
    /// Indica si está activo.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Órdenes de laboratorio asociadas.
    /// </summary>
    public ICollection<LabOrder> LabOrders { get; } = new List<LabOrder>();
}
