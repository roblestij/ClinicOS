using OS.Domain.Common;
using System.Collections.ObjectModel;
using OS.Domain.Enums;

namespace OS.Domain.Entities;

/// <summary>
/// Representa a paciente en el sistema de salud.
/// Contiene información demográfica y médica.
/// </summary>
public class Patient : AggregateRoot
{
    /// <summary>
    /// Obtiene o establece el nombre del paciente.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el apellido del paciente.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece la fecha de nacimiento del paciente.
    /// </summary>
    public DateTime DateOfBirth { get; set; }

    /// <summary>
    /// Obtiene o establece el número de identificación del paciente (Cédula).
    /// </summary>
    public string? Cedula { get; set; }

    /// <summary>
    /// Obtiene o establece el género del paciente.
    /// </summary>
    public Gender? Gender { get; set; }

    /// <summary>
    /// Obtiene o establece el número de expediente médico asignado al paciente.
    /// </summary>
    public string? MedicalRecordNumber { get; set; }

    /// <summary>
    /// Obtiene o establece el número de teléfono del paciente.
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Obtiene o establece el correo electrónico del paciente.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Obtiene o establece la dirección del paciente.
    /// </summary>
    public string? Address { get; set; }

    /// <summary>
    /// Obtiene o establece notas adicionales sobre el paciente.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Obtiene o establece un valor que indica si la cuenta del paciente está bloqueada.
    /// </summary>
    public bool IsBlocked { get; set; }

    /// <summary>
    /// Obtiene o establece la fecha y hora en que se bloqueó al paciente.
    /// </summary>
    public DateTime? BlockedAt { get; set; }

    /// <summary>
    /// Obtiene o establece el motivo del bloqueo de la cuenta del paciente.
    /// </summary>
    public string? BlockReason { get; set; }

    /// <summary>
    /// Obtiene la colección de expedientes médicos de este paciente.
    /// </summary>
    public Collection<MedicalRecord> MedicalHistory { get; } = new();

    /// <summary>
    /// Obtiene la colección de citas de este paciente.
    /// </summary>
    public Collection<Appointment> Appointments { get; } = new();

    /// <summary>
    /// Obtiene el nombre completo del paciente (Nombre + Apellido).
    /// </summary>
    public string FullName => $"{FirstName} {LastName}".Trim();

    /// <summary>
    /// Bloquea la cuenta del paciente con un motivo.
    /// </summary>
    /// <param name="reason">El motivo del bloqueo de la cuenta.</param>
    /// <param name="blockedBy">El ID del usuario que bloqueó la cuenta.</param>
    public void Block(string reason, Guid blockedBy)
    {
        IsBlocked = true;
        BlockReason = reason;
        BlockedAt = DateTime.UtcNow;
        UpdatedBy = blockedBy;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Desbloquea la cuenta del paciente.
    /// </summary>
    /// <param name="unblockedBy">El ID del usuario que desbloqueó la cuenta.</param>
    public void Unblock(Guid unblockedBy)
    {
        IsBlocked = false;
        BlockReason = null;
        BlockedAt = null;
        UpdatedBy = unblockedBy;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Agrega un expediente médico al historial del paciente.
    /// </summary>
    /// <param name="record">El expediente médico a agregar.</param>
    public void AddMedicalRecord(MedicalRecord record)
    {
        record.PatientId = Id;
        MedicalHistory.Add(record);
    }

    /// <summary>
    /// Agrega una cita para el paciente.
    /// </summary>
    /// <param name="appointment">La cita a agregar.</param>
    public void AddAppointment(Appointment appointment)
    {
        appointment.PatientId = Id;
        Appointments.Add(appointment);
    }
}
