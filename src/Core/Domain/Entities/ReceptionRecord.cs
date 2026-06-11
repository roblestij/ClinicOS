using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Registro de recepción de pacientes.
/// Almacena información del ingreso de pacientes al sistema.
/// </summary>
public class ReceptionRecord : AggregateRoot
{
    /// <summary>
    /// ID del paciente.
    /// </summary>
    public Guid PatientId { get; set; }

    /// <summary>
    /// Fecha y hora de llegada.
    /// </summary>
    public DateTime ArrivalTime { get; set; }

    /// <summary>
    /// Motivo de la visita.
    /// </summary>
    public string ReasonForVisit { get; set; } = string.Empty;

    /// <summary>
    /// Nivel de triaje (1-5, donde 1 es emergencia crítica).
    /// </summary>
    public string TriageLevel { get; set; } = "3";

    /// <summary>
    /// ID de la especialidad asignada (opcional).
    /// </summary>
    public Guid? AssignedSpecialtyId { get; set; }

    /// <summary>
    /// Estado del registro (WAITING, IN_PROGRESS, COMPLETED, CANCELLED).
    /// </summary>
    public string Status { get; set; } = "WAITING";

    /// <summary>
    /// ID del usuario que recibió al paciente.
    /// </summary>
    public Guid ReceivedBy { get; set; }

    /// <summary>
    /// Notas adicionales.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Paciente asociado (navegación).
    /// </summary>
    public Patient? Patient { get; set; }

    /// <summary>
    /// Especialidad asignada (navegación).
    /// </summary>
    public Specialty? AssignedSpecialty { get; set; }

    /// <summary>
    /// Marca el registro como en progreso.
    /// </summary>
    public void MarkInProgress()
    {
        Status = "IN_PROGRESS";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marca el registro como completado.
    /// </summary>
    public void MarkCompleted()
    {
        Status = "COMPLETED";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Cancela el registro.
    /// </summary>
    public void Cancel(string reason)
    {
        Status = "CANCELLED";
        Notes = $"CANCELADO: {reason}";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Asigna una especialidad al registro.
    /// </summary>
    public void AssignSpecialty(Guid specialtyId)
    {
        AssignedSpecialtyId = specialtyId;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Valida que el registro de recepción cumpla los requisitos mínimos de persistencia.
    /// </summary>
    public void ValidateForPersistence()
    {
        if (PatientId == Guid.Empty)
            throw new InvalidOperationException("Reception record must reference a valid patient.");

        if (ArrivalTime == default)
            throw new InvalidOperationException("Arrival time must be recorded.");

        if (string.IsNullOrWhiteSpace(ReasonForVisit))
            throw new InvalidOperationException("Reason for visit is required.");

        if (!int.TryParse(TriageLevel, out var triage) || triage < 1 || triage > 5)
            throw new InvalidOperationException("Triage level must be a numeric value between 1 and 5.");

        if (ReceivedBy == Guid.Empty)
            throw new InvalidOperationException("The receiving user must be recorded.");

        if (string.IsNullOrWhiteSpace(Status))
            throw new InvalidOperationException("Reception status is required.");

        var allowedStatuses = new[] { "WAITING", "IN_PROGRESS", "COMPLETED", "CANCELLED" };
        if (!Array.Exists(allowedStatuses, s => s.Equals(Status, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Reception record status '{Status}' is invalid.");
    }
}
