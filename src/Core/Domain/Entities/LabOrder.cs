using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Orden de laboratorio.
/// Solicitud de análisis de laboratorio para un paciente.
/// </summary>
public class LabOrder : AggregateRoot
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
    /// Fecha de toma de muestra.
    /// </summary>
    public DateTime? SampleCollectionDate { get; set; }

    /// <summary>
    /// Fecha de entrega de resultados.
    /// </summary>
    public DateTime? ResultDeliveryDate { get; set; }

    /// <summary>
    /// Estado (PENDING, SAMPLE_COLLECTED, IN_PROGRESS, COMPLETED, CANCELLED).
    /// </summary>
    public string Status { get; set; } = "PENDING";

    /// <summary>
    /// Prioridad (ROUTINE, URGENT, STAT).
    /// </summary>
    public string Priority { get; set; } = "ROUTINE";

    /// <summary>
    /// Diagnóstico clínico.
    /// </summary>
    public string? ClinicalDiagnosis { get; set; }

    /// <summary>
    /// Notas adicionales.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Paciente asociado (navegación).
    /// </summary>
    public Patient? Patient { get; set; }

    /// <summary>
    /// Pruebas solicitadas.
    /// </summary>
    public ICollection<LabOrderTest> LabOrderTests { get; } = new List<LabOrderTest>();

    /// <summary>
    /// Resultados de laboratorio.
    /// </summary>
    public ICollection<LabResult> LabResults { get; } = new List<LabResult>();

    /// <summary>
    /// Adjuntos (informes externos, ORU, PDF).
    /// </summary>
    public ICollection<LabOrderAttachment> Attachments { get; } = new List<LabOrderAttachment>();

    /// <summary>
    /// Marca la muestra como recolectada.
    /// </summary>
    public void MarkSampleCollected()
    {
        SampleCollectionDate = DateTime.UtcNow;
        Status = "SAMPLE_COLLECTED";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Inicia el procesamiento.
    /// </summary>
    public void StartProcessing()
    {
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
