using OS.Application.Interfaces;
using OS.Application.Mappers.Legacy;

namespace OS.Application.Validators.Legacy;

/// <summary>
/// Validador de datos de importación desde sistemas heredados.
/// </summary>
public static class ImportValidator
{
    /// <summary>
    /// Valida datos de paciente.
    /// </summary>
    public static List<string> ValidatePatient(LegacyPatientDto patient)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(patient.FirstName))
            errors.Add("FirstName es requerido");

        if (string.IsNullOrWhiteSpace(patient.LastName))
            errors.Add("LastName es requerido");

        if (patient.DateOfBirth == default)
            errors.Add("DateOfBirth es requerido");

        if (patient.DateOfBirth > DateTime.Today)
            errors.Add("DateOfBirth no puede ser futuro");

        if (string.IsNullOrWhiteSpace(patient.Gender))
            errors.Add("Gender es requerido");

        return errors;
    }

    /// <summary>
    /// Valida datos de expediente médico.
    /// </summary>
    public static List<string> ValidateMedicalRecord(LegacyMedicalRecordDto record)
    {
        var errors = new List<string>();

        if (record.PatientId == Guid.Empty)
            errors.Add("PatientId es requerido");

        if (string.IsNullOrWhiteSpace(record.ChiefComplaint))
            errors.Add("ChiefComplaint es requerido");

        return errors;
    }

    /// <summary>
    /// Valida datos de usuario.
    /// </summary>
    public static List<string> ValidateUser(LegacyUserDto user)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(user.Username))
            errors.Add("Username es requerido");

        if (string.IsNullOrWhiteSpace(user.FullName))
            errors.Add("FullName es requerido");

        if (string.IsNullOrWhiteSpace(user.Email))
            errors.Add("Email es requerido");

        if (!IsValidEmail(user.Email))
            errors.Add("Email no tiene formato válido");

        if (string.IsNullOrWhiteSpace(user.Role))
            errors.Add("Role es requerido");

        return errors;
    }

    /// <summary>
    /// Valida datos de cita.
    /// </summary>
    public static List<string> ValidateAppointment(LegacyAppointmentDto appointment)
    {
        var errors = new List<string>();

        if (appointment.PatientId == Guid.Empty)
            errors.Add("PatientId es requerido");

        if (appointment.DoctorId == Guid.Empty)
            errors.Add("DoctorId es requerido");

        if (appointment.AppointmentDate == default)
            errors.Add("AppointmentDate es requerido");

        if (appointment.AppointmentDate < DateTime.Today)
            errors.Add("AppointmentDate no puede ser pasado");

        if (string.IsNullOrWhiteSpace(appointment.Reason))
            errors.Add("Reason es requerido");

        return errors;
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
}
