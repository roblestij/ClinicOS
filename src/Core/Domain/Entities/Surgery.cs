using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Procedimiento quirúrgico.
/// Define tipos de cirugías disponibles en el quirófano.
/// </summary>
public class Surgery : AggregateRoot
{
    /// <summary>
    /// Código del procedimiento.
    /// </summary>
    public string ProcedureCode { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del procedimiento.
    /// </summary>
    public string ProcedureName { get; set; } = string.Empty;

    /// <summary>
    /// Descripción.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Categoría (GENERAL, ORTHOPEDIC, CARDIAC, NEUROLOGICAL, OPHTHALMIC).
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Duración estimada en minutos.
    /// </summary>
    public int EstimatedDurationMinutes { get; set; }

    /// <summary>
    /// Precio del procedimiento.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Requiere hospitalización.
    /// </summary>
    public bool RequiresHospitalization { get; set; }

    /// <summary>
    /// Tipo de anestesia (LOCAL, REGIONAL, GENERAL).
    /// </summary>
    public string AnesthesiaType { get; set; } = string.Empty;

    /// <summary>
    /// Instrucciones preoperatorias.
    /// </summary>
    public string? PreoperativeInstructions { get; set; }

    /// <summary>
    /// Indica si está activo.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Programaciones quirúrgicas asociadas.
    /// </summary>
    public ICollection<SurgerySchedule> SurgerySchedules { get; } = new List<SurgerySchedule>();
}
