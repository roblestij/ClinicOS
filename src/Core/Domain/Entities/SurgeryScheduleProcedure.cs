using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Procedimiento dentro de una programación quirúrgica.
/// Relación muchos-a-muchos entre SurgerySchedule y Surgery.
/// </summary>
public class SurgeryScheduleProcedure : AggregateRoot
{
    /// <summary>
    /// ID de la programación quirúrgica.
    /// </summary>
    public Guid SurgeryScheduleId { get; set; }

    /// <summary>
    /// ID del procedimiento.
    /// </summary>
    public Guid SurgeryId { get; set; }

    /// <summary>
    /// Precio aplicado (puede variar del precio base).
    /// </summary>
    public decimal AppliedPrice { get; set; }

    /// <summary>
    /// Programación quirúrgica asociada (navegación).
    /// </summary>
    public SurgerySchedule? SurgerySchedule { get; set; }

    /// <summary>
    /// Procedimiento quirúrgico asociado (navegación).
    /// </summary>
    public Surgery? Surgery { get; set; }
}
