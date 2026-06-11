using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Ingreso de paciente a Medicina Interna.
/// Gestiona estadía de pacientes y administración de recursos/medicamentos.
/// </summary>
public class InpatientAdmission : AggregateRoot
{
    /// <summary>
    /// ID del paciente.
    /// </summary>
    public Guid PatientId { get; set; }

    /// <summary>
    /// Fecha de ingreso.
    /// </summary>
    public DateTime AdmissionDate { get; set; }

    /// <summary>
    /// Fecha de alta (opcional).
    /// </summary>
    public DateTime? DischargeDate { get; set; }

    /// <summary>
    /// Número de habitación.
    /// </summary>
    public string RoomNumber { get; set; } = string.Empty;

    /// <summary>
    /// Número de cama.
    /// </summary>
    public string BedNumber { get; set; } = string.Empty;

    /// <summary>
    /// Motivo del ingreso.
    /// </summary>
    public string AdmissionReason { get; set; } = string.Empty;

    /// <summary>
    /// ID del médico tratante.
    /// </summary>
    public Guid AttendingPhysicianId { get; set; }

    /// <summary>
    /// Estado del ingreso (ACTIVE, DISCHARGED, TRANSFERRED).
    /// </summary>
    public string Status { get; set; } = "ACTIVE";

    /// <summary>
    /// Notas de evolución.
    /// </summary>
    public string? ProgressNotes { get; set; }

    /// <summary>
    /// Paciente asociado (navegación).
    /// </summary>
    public Patient? Patient { get; set; }

    /// <summary>
    /// Asignaciones de recursos.
    /// </summary>
    public ICollection<ResourceAllocation> ResourceAllocations { get; } = new List<ResourceAllocation>();

    /// <summary>
    /// Registra el alta del paciente.
    /// </summary>
    public void Discharge()
    {
        DischargeDate = DateTime.UtcNow;
        Status = "DISCHARGED";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Transfiere al paciente a otra unidad.
    /// </summary>
    public void Transfer(string destination)
    {
        Status = "TRANSFERRED";
        ProgressNotes = $"TRANSFERIDO A: {destination}";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Agrega notas de evolución.
    /// </summary>
    public void AddProgressNotes(string notes)
    {
        ProgressNotes = string.IsNullOrEmpty(ProgressNotes) 
            ? notes 
            : $"{ProgressNotes}\n\n{DateTime.UtcNow:yyyy-MM-dd HH:mm}: {notes}";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Obtiene la duración de la estadía en días.
    /// </summary>
    public int GetLengthOfStay()
    {
        var endDate = DischargeDate ?? DateTime.UtcNow;
        return (endDate - AdmissionDate).Days;
    }
}
