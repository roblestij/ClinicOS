using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Prueba dentro de una orden de laboratorio.
/// Relación muchos-a-muchos entre LabOrder y LabTest.
/// </summary>
public class LabOrderTest : AggregateRoot
{
    /// <summary>
    /// ID de la orden de laboratorio.
    /// </summary>
    public Guid LabOrderId { get; set; }

    /// <summary>
    /// ID de la prueba.
    /// </summary>
    public Guid LabTestId { get; set; }

    /// <summary>
    /// Precio aplicado (puede variar del precio base).
    /// </summary>
    public decimal AppliedPrice { get; set; }

    /// <summary>
    /// Orden de laboratorio asociada (navegación).
    /// </summary>
    public LabOrder? LabOrder { get; set; }

    /// <summary>
    /// Prueba de laboratorio asociada (navegación).
    /// </summary>
    public LabTest? LabTest { get; set; }
}
