using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Programación quirúrgica.
/// Agenda de cirugías programadas en el quirófano.
/// </summary>
public class SurgerySchedule : AggregateRoot
{
    /// <summary>
    /// ID del paciente.
    /// </summary>
    public Guid PatientId { get; set; }

    /// <summary>
    /// ID del cirujano principal.
    /// </summary>
    public Guid SurgeonId { get; set; }

    /// <summary>
    /// ID del anestesiólogo.
    /// </summary>
    public Guid? AnesthesiologistId { get; set; }

    /// <summary>
    /// Fecha y hora programada.
    /// </summary>
    public DateTime ScheduledDateTime { get; set; }

    /// <summary>
    /// Fecha y hora de inicio real.
    /// </summary>
    public DateTime? ActualStartDateTime { get; set; }

    /// <summary>
    /// Fecha y hora de fin real.
    /// </summary>
    public DateTime? ActualEndDateTime { get; set; }

    /// <summary>
    /// Estado del flujo quirúrgico (ver <see cref="SurgicalWorkflowStatus"/>).
    /// </summary>
    public string Status { get; set; } = SurgicalWorkflowStatus.Programada;

    /// <summary>
    /// Prioridad (ROUTINE, URGENT, EMERGENCY).
    /// </summary>
    public string Priority { get; set; } = "ROUTINE";

    /// <summary>
    /// Número de quirófano.
    /// </summary>
    public string OperatingRoomNumber { get; set; } = string.Empty;

    /// <summary>
    /// Diagnóstico preoperatorio.
    /// </summary>
    public string? PreoperativeDiagnosis { get; set; }

    /// <summary>
    /// Notas preoperatorias.
    /// </summary>
    public string? PreoperativeNotes { get; set; }

    /// <summary>
    /// Notas intraoperatorias.
    /// </summary>
    public string? IntraoperativeNotes { get; set; }

    /// <summary>
    /// Notas postoperatorias.
    /// </summary>
    public string? PostoperativeNotes { get; set; }

    /// <summary>
    /// Paciente asociado (navegación).
    /// </summary>
    public Patient? Patient { get; set; }

    /// <summary>
    /// Procedimientos quirúrgicos.
    /// </summary>
    public ICollection<SurgeryScheduleProcedure> SurgeryScheduleProcedures { get; } = new List<SurgeryScheduleProcedure>();

    public void ConfirmSurgery()
    {
        Status = SurgicalWorkflowStatus.Confirmada;
        UpdatedAt = DateTime.UtcNow;
    }

    public void BeginPreparation()
    {
        Status = SurgicalWorkflowStatus.Preparacion;
        UpdatedAt = DateTime.UtcNow;
    }

    public void PerformTimeOut()
    {
        Status = SurgicalWorkflowStatus.TimeOut;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Inicia la cirugía.
    /// </summary>
    public void StartSurgery()
    {
        ActualStartDateTime = DateTime.UtcNow;
        Status = SurgicalWorkflowStatus.Procedimiento;
        UpdatedAt = DateTime.UtcNow;
    }

    public void PerformSignOut()
    {
        Status = SurgicalWorkflowStatus.SignOut;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Completa la cirugía.
    /// </summary>
    public void CompleteSurgery()
    {
        ActualEndDateTime = DateTime.UtcNow;
        Status = SurgicalWorkflowStatus.Finalizada;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Cancela la cirugía.
    /// </summary>
    public void CancelSurgery(string reason)
    {
        Status = SurgicalWorkflowStatus.Cancelada;
        PostoperativeNotes = $"CANCELADO: {reason}";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Pospone la cirugía (reprogramación).
    /// </summary>
    public void PostponeSurgery(DateTime newDateTime, string reason)
    {
        ScheduledDateTime = newDateTime;
        Status = SurgicalWorkflowStatus.Programada;
        PostoperativeNotes = $"REPROGRAMADO: {reason}. Nueva fecha: {newDateTime}";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Obtiene la duración real en minutos.
    /// </summary>
    public int? GetActualDurationMinutes()
    {
        if (ActualStartDateTime.HasValue && ActualEndDateTime.HasValue)
        {
            return (int)(ActualEndDateTime.Value - ActualStartDateTime.Value).TotalMinutes;
        }
        return null;
    }

    /// <summary>
    /// Valida los datos mínimos requeridos para programar una cirugía.
    /// </summary>
    public void ValidateForScheduling()
    {
        if (PatientId == Guid.Empty)
            throw new InvalidOperationException("Surgery schedule must reference a valid patient.");

        if (SurgeonId == Guid.Empty)
            throw new InvalidOperationException("A primary surgeon must be assigned before scheduling surgery.");

        if (ScheduledDateTime == default)
            throw new InvalidOperationException("Scheduled date and time are required for surgery planning.");

        if (string.IsNullOrWhiteSpace(OperatingRoomNumber))
            throw new InvalidOperationException("An operating room number is required for surgery scheduling.");

        if (string.IsNullOrWhiteSpace(Status))
            throw new InvalidOperationException("Surgery status must be defined.");
    }

    /// <summary>
    /// Valida que el procedimiento tenga los elementos mínimos antes de iniciar la intervención.
    /// </summary>
    public void ValidateBeforeProcedureStart()
    {
        if (string.IsNullOrWhiteSpace(OperatingRoomNumber))
            throw new InvalidOperationException("Operating room must be specified before starting the procedure.");

        // Anesthesiologist assignment and preoperative diagnosis are not mandatory
        // for simple workflow state transitions in baseline scenarios.
    }
}
