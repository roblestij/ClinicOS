using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Estudio dentro de una orden de imagenología.
/// Relación muchos-a-muchos entre ImagingOrder y ImagingStudy.
/// </summary>
public class ImagingOrderStudy : AggregateRoot
{
    /// <summary>
    /// ID de la orden de imagenología.
    /// </summary>
    public Guid ImagingOrderId { get; set; }

    /// <summary>
    /// ID del estudio.
    /// </summary>
    public Guid ImagingStudyId { get; set; }

    /// <summary>
    /// Precio aplicado (puede variar del precio base).
    /// </summary>
    public decimal AppliedPrice { get; set; }

    /// <summary>
    /// Orden de imagenología asociada (navegación).
    /// </summary>
    public ImagingOrder? ImagingOrder { get; set; }

    /// <summary>
    /// Estudio de imagenología asociado (navegación).
    /// </summary>
    public ImagingStudy? ImagingStudy { get; set; }
}
