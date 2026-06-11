using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Estudio de imagenología.
/// Define tipos de estudios de imagen disponibles (rayos X, MRI, CT, ultrasonido).
/// </summary>
public class ImagingStudy : AggregateRoot
{
    /// <summary>
    /// Código del estudio.
    /// </summary>
    public string StudyCode { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del estudio.
    /// </summary>
    public string StudyName { get; set; } = string.Empty;

    /// <summary>
    /// Descripción.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Modalidad (XRAY, CT, MRI, ULTRASOUND, MAMMOGRAPHY).
    /// </summary>
    public string Modality { get; set; } = string.Empty;

    /// <summary>
    /// Categoría (SKELETAL, ABDOMINAL, THORACIC, NEUROLOGICAL).
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Precio del estudio.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Tiempo estimado de procesamiento en horas.
    /// </summary>
    public int ProcessingTimeHours { get; set; }

    /// <summary>
    /// Requiere contraste.
    /// </summary>
    public bool RequiresContrast { get; set; }

    /// <summary>
    /// Instrucciones de preparación.
    /// </summary>
    public string? PreparationInstructions { get; set; }

    /// <summary>
    /// Indica si está activo.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Órdenes de imagenología asociadas.
    /// </summary>
    public ICollection<ImagingOrder> ImagingOrders { get; } = new List<ImagingOrder>();
}
