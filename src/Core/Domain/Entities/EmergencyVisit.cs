using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Visita de urgencias.
/// Registra la atención de pacientes en el departamento de urgencias.
/// </summary>
public class EmergencyVisit : AggregateRoot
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
    /// Fecha y hora de triaje.
    /// </summary>
    public DateTime? TriageTime { get; set; }

    /// <summary>
    /// Nivel de triaje (1-CRÍTICO, 2-EMERGENCIA, 3-URGENTE, 4-MENOS URGENTE, 5-NO URGENTE).
    /// </summary>
    public string TriageLevel { get; set; } = string.Empty;

    /// <summary>
    /// ID del médico tratante.
    /// </summary>
    public Guid? AttendingPhysicianId { get; set; }

    /// <summary>
    /// Fecha y hora de inicio de atención.
    /// </summary>
    public DateTime? ConsultationStartTime { get; set; }

    /// <summary>
    /// Fecha y hora de fin de atención.
    /// </summary>
    public DateTime? ConsultationEndTime { get; set; }

    /// <summary>
    /// Estado (ARRIVED, TRIAGED, IN_CONSULTATION, DISCHARGED, ADMITTED, TRANSFERRED, DECEASED).
    /// </summary>
    public string Status { get; set; } = "ARRIVED";

    /// <summary>
    /// Motivo de consulta.
    /// </summary>
    public string ChiefComplaint { get; set; } = string.Empty;

    /// <summary>
    /// Diagnóstico principal.
    /// </summary>
    public string? PrimaryDiagnosis { get; set; }

    /// <summary>
    /// Diagnósticos secundarios.
    /// </summary>
    public string? SecondaryDiagnoses { get; set; }

    /// <summary>
    /// Tratamiento administrado.
    /// </summary>
    public string? TreatmentAdministered { get; set; }

    /// <summary>
    /// Notas de evolución.
    /// </summary>
    public string? ProgressNotes { get; set; }

    /// <summary>
    /// Destino del paciente (HOME, ADMISSION, TRANSFER, DEATH).
    /// </summary>
    public string? Disposition { get; set; }

    /// <summary>
    /// Paciente asociado (navegación).
    /// </summary>
    public Patient? Patient { get; set; }

    /// <summary>
    /// Registra el triaje.
    /// </summary>
    public void PerformTriage(string triageLevel)
    {
        TriageTime = DateTime.UtcNow;
        TriageLevel = triageLevel;
        Status = "TRIAGED";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Inicia la consulta.
    /// </summary>
    public void StartConsultation(Guid physicianId)
    {
        AttendingPhysicianId = physicianId;
        ConsultationStartTime = DateTime.UtcNow;
        Status = "IN_CONSULTATION";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Completa la visita con alta.
    /// </summary>
    public void Discharge(string disposition, string diagnosis)
    {
        ConsultationEndTime = DateTime.UtcNow;
        Status = "DISCHARGED";
        Disposition = disposition;
        PrimaryDiagnosis = diagnosis;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Admite al paciente.
    /// </summary>
    public void Admit(string diagnosis)
    {
        ConsultationEndTime = DateTime.UtcNow;
        Status = "ADMITTED";
        Disposition = "ADMISSION";
        PrimaryDiagnosis = diagnosis;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Transfiere al paciente.
    /// </summary>
    public void Transfer(string destination)
    {
        ConsultationEndTime = DateTime.UtcNow;
        Status = "TRANSFERRED";
        Disposition = $"TRANSFER TO {destination}";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Registra el fallecimiento.
    /// </summary>
    public void RecordDeath(string cause)
    {
        ConsultationEndTime = DateTime.UtcNow;
        Status = "DECEASED";
        Disposition = "DEATH";
        PrimaryDiagnosis = cause;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Obtiene el tiempo de espera en minutos.
    /// </summary>
    public int? GetWaitTimeMinutes()
    {
        if (TriageTime.HasValue)
        {
            return (int)(TriageTime.Value - ArrivalTime).TotalMinutes;
        }
        return null;
    }

    /// <summary>
    /// Obtiene la duración de la consulta en minutos.
    /// </summary>
    public int? GetConsultationDurationMinutes()
    {
        if (ConsultationStartTime.HasValue && ConsultationEndTime.HasValue)
        {
            return (int)(ConsultationEndTime.Value - ConsultationStartTime.Value).TotalMinutes;
        }
        return null;
    }
}
