using OS.Domain.Enums;
using OS.Domain.Entities;

namespace OS.Application.Mappers.Legacy;

/// <summary>
/// Mapeador para datos de sistemas heredados.
/// Convierte datos de origen a entidades de ClinicOS.
/// </summary>
public static class LegacyMapper
{
    /// <summary>
    /// Mapea datos de paciente desde sistema heredado.
    /// </summary>
    public static OS.Domain.Entities.Patient MapPatient(LegacyPatientDto legacyPatient)
    {
        return new OS.Domain.Entities.Patient
        {
            FirstName = legacyPatient.FirstName,
            LastName = legacyPatient.LastName,
            DateOfBirth = legacyPatient.DateOfBirth,
            Gender = MapGender(legacyPatient.Gender),
            Phone = legacyPatient.PhoneNumber,
            Email = legacyPatient.Email,
            Address = legacyPatient.Address
        };
    }

    /// <summary>
    /// Mapea género desde string a enum Gender.
    /// </summary>
    public static Gender? MapGender(string genderString)
    {
        if (string.IsNullOrWhiteSpace(genderString))
            return null;

        return genderString.ToLowerInvariant() switch
        {
            "m" or "male" or "masculino" => Gender.Male,
            "f" or "female" or "femenino" => Gender.Female,
            "o" or "other" or "otro" => Gender.Other,
            _ => null
        };
    }

    /// <summary>
    /// Mapea datos de expediente médico desde sistema heredado.
    /// </summary>
    public static OS.Domain.Entities.MedicalRecord MapMedicalRecord(LegacyMedicalRecordDto legacyRecord)
    {
        return new OS.Domain.Entities.MedicalRecord
        {
            PatientId = legacyRecord.PatientId,
            Diagnosis = legacyRecord.Diagnosis,
            Treatment = legacyRecord.Treatment,
            Notes = legacyRecord.Notes
        };
    }

    /// <summary>
    /// Mapea datos de usuario desde sistema heredado.
    /// </summary>
    public static OS.Domain.Entities.User MapUser(LegacyUserDto legacyUser)
    {
        return new OS.Domain.Entities.User
        {
            Username = legacyUser.Username,
            FullName = legacyUser.FullName,
            Email = legacyUser.Email,
            Role = legacyUser.Role,
            IsActive = true
        };
    }

    /// <summary>
    /// Mapea datos de cita desde sistema heredado.
    /// </summary>
    public static OS.Domain.Entities.Appointment MapAppointment(LegacyAppointmentDto legacyAppointment)
    {
        return new OS.Domain.Entities.Appointment
        {
            PatientId = legacyAppointment.PatientId,
            DoctorId = legacyAppointment.DoctorId,
            AppointmentDate = legacyAppointment.AppointmentDate,
            Reason = legacyAppointment.Reason,
            Status = Enum.Parse<AppointmentStatus>(legacyAppointment.Status, true)
        };
    }
}

/// <summary>
/// DTO de paciente desde sistema heredado.
/// </summary>
public class LegacyPatientDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string EmergencyContact { get; set; } = string.Empty;
    public string EmergencyPhone { get; set; } = string.Empty;
}

/// <summary>
/// DTO de expediente médico desde sistema heredado.
/// </summary>
public class LegacyMedicalRecordDto
{
    public Guid PatientId { get; set; }
    public string ChiefComplaint { get; set; } = string.Empty;
    public string HistoryOfPresentIllness { get; set; } = string.Empty;
    public string PhysicalExamination { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string Treatment { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}

/// <summary>
/// DTO de usuario desde sistema heredado.
/// </summary>
public class LegacyUserDto
{
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

/// <summary>
/// DTO de cita desde sistema heredado.
/// </summary>
public class LegacyAppointmentDto
{
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime AppointmentDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
