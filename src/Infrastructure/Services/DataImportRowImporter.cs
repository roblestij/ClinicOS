using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

internal sealed class DataImportRowImporter
{
    private readonly ClinicDbContext _db;
    private readonly IEncryptionService? _encryption;

    public DataImportRowImporter(ClinicDbContext db, IEncryptionService? encryption = null)
    {
        _db = db;
        _encryption = encryption;
    }

    public async Task<bool> ImportPatientRowAsync(string[] values, ImportConfiguration configuration, CancellationToken cancellationToken)
    {
        if (values.Length < 3)
            return false;

        var firstName = values[0].Trim();
        var lastName = values[1].Trim();
        if (!DateTime.TryParse(values[2], out var dob))
            return false;

        var cedula = values.Length > 3 ? values[3].Trim() : null;
        var storedCedula = ProtectSensitiveValue(cedula, configuration.EncryptSensitiveData);
        if (!string.IsNullOrWhiteSpace(storedCedula) && configuration.UpdateExisting)
        {
            var existing = await _db.Patients.FirstOrDefaultAsync(p => p.Cedula == storedCedula, cancellationToken);
            if (existing is not null)
            {
                existing.FirstName = firstName;
                existing.LastName = lastName;
                existing.DateOfBirth = dob;
                await _db.SaveChangesAsync(cancellationToken);
                return true;
            }
        }

        if (!configuration.CreateNew)
            return false;

        _db.Patients.Add(new Patient
        {
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = dob,
            Cedula = storedCedula,
            Gender = Gender.Unknown
        });
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private string? ProtectSensitiveValue(string? value, bool encrypt)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (!encrypt || _encryption is null)
            return value.Trim();

        return $"enc:{_encryption.Encrypt(value.Trim())}";
    }

    public async Task<bool> ImportMedicalRecordRowAsync(string[] values, CancellationToken cancellationToken)
    {
        if (values.Length < 4 || !Guid.TryParse(values[0], out var patientId) || !Guid.TryParse(values[1], out var doctorId))
            return false;

        _db.MedicalRecords.Add(new MedicalRecord
        {
            PatientId = patientId,
            DoctorId = doctorId,
            Diagnosis = values[2],
            Notes = values.Length > 3 ? values[3] : null,
            Date = values.Length > 4 && DateTime.TryParse(values[4], out var created) ? created : DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ImportAppointmentRowAsync(string[] values, CancellationToken cancellationToken)
    {
        if (values.Length < 3 || !Guid.TryParse(values[0], out var patientId) || !Guid.TryParse(values[1], out var doctorId))
            return false;

        if (!DateTime.TryParse(values[2], out var scheduled))
            return false;

        _db.Appointments.Add(new Appointment
        {
            PatientId = patientId,
            DoctorId = doctorId,
            AppointmentDate = scheduled,
            Status = AppointmentStatus.Scheduled,
            Notes = values.Length > 3 ? values[3] : null
        });
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ImportLabOrderRowAsync(string[] values, CancellationToken cancellationToken)
    {
        if (values.Length < 3 || !Guid.TryParse(values[0], out var patientId) || !Guid.TryParse(values[1], out var physicianId))
            return false;

        _db.LabOrders.Add(new LabOrder
        {
            PatientId = patientId,
            RequestingPhysicianId = physicianId,
            RequestDate = DateTime.TryParse(values[2], out var d) ? d : DateTime.UtcNow,
            ClinicalDiagnosis = values.Length > 3 ? values[3] : null
        });
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ImportImagingOrderRowAsync(string[] values, CancellationToken cancellationToken)
    {
        if (values.Length < 3 || !Guid.TryParse(values[0], out var patientId) || !Guid.TryParse(values[1], out var physicianId))
            return false;

        _db.ImagingOrders.Add(new ImagingOrder
        {
            PatientId = patientId,
            RequestingPhysicianId = physicianId,
            RequestDate = DateTime.TryParse(values[2], out var d) ? d : DateTime.UtcNow,
            ClinicalIndication = values.Length > 3 ? values[3] : null
        });
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
