using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Orden de imagenología.
/// Solicitud de estudios de imagen para un paciente.
/// </summary>
public class ImagingOrder : AggregateRoot
{
    /// <summary>
    /// ID del paciente.
    /// </summary>
    public Guid PatientId { get; set; }

    /// <summary>
    /// ID del médico solicitante.
    /// </summary>
    public Guid RequestingPhysicianId { get; set; }

    /// <summary>
    /// Fecha de solicitud.
    /// </summary>
    public DateTime RequestDate { get; set; }

    /// <summary>
    /// Fecha programada del estudio.
    /// </summary>
    public DateTime? ScheduledDate { get; set; }

    /// <summary>
    /// Fecha de realización del estudio.
    /// </summary>
    public DateTime? StudyDate { get; set; }

    /// <summary>
    /// Fecha de entrega de resultados.
    /// </summary>
    public DateTime? ResultDeliveryDate { get; set; }

    /// <summary>
    /// Estado (PENDING, SCHEDULED, IN_PROGRESS, COMPLETED, CANCELLED).
    /// </summary>
    public string Status { get; set; } = "PENDING";

    /// <summary>
    /// Prioridad (ROUTINE, URGENT, STAT).
    /// </summary>
    public string Priority { get; set; } = "ROUTINE";

    /// <summary>
    /// Indicación clínica.
    /// </summary>
    public string? ClinicalIndication { get; set; }

    /// <summary>
    /// Notas adicionales.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Paciente asociado (navegación).
    /// </summary>
    public Patient? Patient { get; set; }

    /// <summary>
    /// Estudios solicitados.
    /// </summary>
    public ICollection<ImagingOrderStudy> ImagingOrderStudies { get; } = new List<ImagingOrderStudy>();

    /// <summary>
    /// Resultados de imagenología.
    /// </summary>
    public ICollection<ImagingResult> ImagingResults { get; } = new List<ImagingResult>();

    /// <summary>
    /// Programa el estudio.
    /// </summary>
    public void Schedule(DateTime scheduledDate)
    {
        ScheduledDate = scheduledDate;
        Status = "SCHEDULED";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Inicia el estudio.
    /// </summary>
    public void StartStudy()
    {
        StudyDate = DateTime.UtcNow;
        Status = "IN_PROGRESS";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Completa la orden.
    /// </summary>
    public void Complete()
    {
        Status = "COMPLETED";
        ResultDeliveryDate = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Cancela la orden.
    /// </summary>
    public void Cancel(string reason)
    {
        Status = "CANCELLED";
        Notes = $"CANCELADO: {reason}";
        UpdatedAt = DateTime.UtcNow;
    }
}
