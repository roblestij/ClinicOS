using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OS.Application.Interfaces;
using OS.Application.DTOs;
using OS.Domain.Entities;
using IRuntimeAccessPolicy = OS.Domain.Interfaces.IRuntimeAccessPolicy;

namespace OS.Application.Services;

public sealed class PrivacyRightsService : IPrivacyRightsService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IComplianceManager _complianceManager;
    private readonly IAuditService _auditService;
    private readonly IImmutableAuditService _immutableAuditService;
    private readonly IRuntimeAccessPolicy _accessPolicy;

    public PrivacyRightsService(IUnitOfWork unitOfWork, IComplianceManager complianceManager, IAuditService auditService, IImmutableAuditService immutableAuditService, IRuntimeAccessPolicy accessPolicy)
    {
        _unitOfWork = unitOfWork;
        _complianceManager = complianceManager;
        _auditService = auditService;
        _immutableAuditService = immutableAuditService;
        _accessPolicy = accessPolicy;
    }

    public async Task<ConsentRecord> RecordConsentAsync(Guid subjectId, string subjectType, Guid? acceptedByUserId)
    {
        _accessPolicy.DemandWriteAccess();
        var acceptedAt = DateTime.UtcNow;
        var evidence = $"{subjectId:N}|{subjectType}|{_complianceManager.Settings.Region}|{_complianceManager.Settings.PrivacyNoticeVersion}|{acceptedAt:O}|{acceptedByUserId}";
        var record = new ConsentRecord
        {
            Id = Guid.NewGuid(),
            SubjectId = subjectId,
            SubjectType = subjectType,
            Region = _complianceManager.Settings.Region.ToString(),
            PrivacyNoticeVersion = _complianceManager.Settings.PrivacyNoticeVersion ?? "1.0",
            AcceptedAtUtc = acceptedAt,
            AcceptedByUserId = acceptedByUserId,
            EvidenceHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(evidence)))
        };

        await _unitOfWork.Repository<ConsentRecord>().AddAsync(record);
        await _unitOfWork.SaveChangesAsync();
        await _auditService.LogAsync("CONSENT_ACCEPTED", nameof(ConsentRecord), record.Id.ToString(), null, evidence);
        return record;
    }

    public async Task<ArcoRequest> OpenArcoRequestAsync(Guid patientId, ArcoRequestType requestType)
    {
        _accessPolicy.DemandWriteAccess();
        var request = new ArcoRequest
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            RequestType = requestType,
            RequestedAtUtc = DateTime.UtcNow,
            DueAtUtc = DateTime.UtcNow.AddDays(20),
            Status = ArcoRequestStatus.Pending
        };

        await _unitOfWork.Repository<ArcoRequest>().AddAsync(request);
        await _unitOfWork.SaveChangesAsync();
        await _auditService.LogAsync("ARCO_OPENED", nameof(ArcoRequest), request.Id.ToString(), null, requestType.ToString());
        await LogArcoImmutableAsync(MapArcoEventType(requestType), patientId, request.Id, requestType.ToString(), null);
        return request;
    }

    public async Task ResolveArcoRequestAsync(Guid requestId, string resolutionNotes)
    {
        _accessPolicy.DemandWriteAccess();
        var request = await _unitOfWork.Repository<ArcoRequest>().GetByIdAsync(requestId)
            ?? throw new InvalidOperationException($"ARCO request not found: {requestId}");

        request.Status = ArcoRequestStatus.Approved;
        request.ResolutionNotes = resolutionNotes;
        request.ResolvedAtUtc = DateTime.UtcNow;

        await _unitOfWork.Repository<ArcoRequest>().UpdateAsync(request);
        await _unitOfWork.SaveChangesAsync();
        await _auditService.LogAsync("ARCO_RESOLVED", nameof(ArcoRequest), request.Id.ToString(), null, resolutionNotes);
        await LogArcoImmutableAsync(MapArcoEventType(request.RequestType), request.PatientId, request.Id, resolutionNotes, null);
    }

    public async Task<string> ExportPatientDataAsync(Guid patientId, string exportedByUserId)
    {
        _accessPolicy.DemandWriteAccess();
        
        var patient = await _unitOfWork.Repository<Patient>().GetByIdAsync(patientId);
        if (patient == null)
            throw new InvalidOperationException($"Patient not found: {patientId}");

        var medicalRecords = await _unitOfWork.Repository<MedicalRecord>()
            .FindAsync(r => r.PatientId == patientId);
        
        var appointments = await _unitOfWork.Repository<Appointment>()
            .FindAsync(a => a.PatientId == patientId);

        var exportData = new
        {
            ExportType = "ARCO_EXPORT",
            ExportedAtUtc = DateTime.UtcNow,
            ExportedBy = exportedByUserId,
            Patient = new
            {
                patient.Id,
                patient.FirstName,
                patient.LastName,
                patient.DateOfBirth,
                patient.Gender,
                patient.Email,
                patient.Phone,
                patient.Address,
                patient.Cedula,
                patient.MedicalRecordNumber,
                patient.CreatedAt,
                patient.UpdatedAt
            },
            MedicalRecords = medicalRecords.Select(r => new
            {
                r.Id,
                r.Date,
                r.DiagnosisCode,
                r.Diagnosis,
                r.Notes,
                r.Treatment,
                r.Prescription,
                r.DoctorName,
                r.CreatedAt
            }),
            Appointments = appointments.Select(a => new
            {
                a.Id,
                a.AppointmentDate,
                a.Status,
                a.Reason,
                a.Notes,
                a.DurationMinutes
            })
        };

        var json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions { WriteIndented = true });
        
        await _auditService.LogAsync(
            "ARCO_EXPORT",
            nameof(Patient),
            patientId.ToString(),
            null,
            $"Patient data exported by {exportedByUserId}. Records: {medicalRecords.Count()}, Appointments: {appointments.Count()}");
        await LogArcoImmutableAsync("ARCO_ACCESS", patientId, patientId, $"exportedBy={exportedByUserId}", exportedByUserId);

        return json;
    }

    /// <summary>
    /// Derecho de Rectificacion (LFPDPPP Art. 24 / HIPAA §164.526).
    /// Actualiza un campo demografico del paciente con trazabilidad.
    /// </summary>
    public async Task RectifyPatientDataAsync(Guid patientId, string fieldName, string newValue, string rectifiedByUserId)
    {
        _accessPolicy.DemandWriteAccess();

        var patient = await _unitOfWork.Repository<Patient>().GetByIdAsync(patientId)
            ?? throw new InvalidOperationException($"Patient not found: {patientId}");

        var oldValue = fieldName switch
        {
            nameof(Patient.FirstName) => patient.FirstName,
            nameof(Patient.LastName) => patient.LastName,
            nameof(Patient.Email) => patient.Email ?? string.Empty,
            nameof(Patient.Phone) => patient.Phone ?? string.Empty,
            nameof(Patient.Address) => patient.Address ?? string.Empty,
            _ => throw new ArgumentException($"Campo no permitido para rectificacion ARCO: {fieldName}", nameof(fieldName))
        };

        switch (fieldName)
        {
            case nameof(Patient.FirstName): patient.FirstName = newValue; break;
            case nameof(Patient.LastName): patient.LastName = newValue; break;
            case nameof(Patient.Email): patient.Email = newValue; break;
            case nameof(Patient.Phone): patient.Phone = newValue; break;
            case nameof(Patient.Address): patient.Address = newValue; break;
        }

        patient.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Repository<Patient>().UpdateAsync(patient);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(
            "ARCO_RECTIFICATION",
            nameof(Patient),
            patientId.ToString(),
            $"{fieldName}={oldValue}",
            $"{fieldName}={newValue} | rectifiedBy={rectifiedByUserId}");
        await LogArcoImmutableAsync("ARCO_RECTIFICATION", patientId, patientId, $"{fieldName}={newValue}", rectifiedByUserId);
    }

    /// <summary>
    /// Derecho de Cancelacion (LFPDPPP Art. 25). Anonimiza PII demografica preservando
    /// expediente clinico (obligacion legal de retencion 5-6 anios). NO elimina registros.
    /// </summary>
    public async Task AnonymizePatientDataAsync(Guid patientId, string reason, string anonymizedByUserId)
    {
        _accessPolicy.DemandWriteAccess();

        var patient = await _unitOfWork.Repository<Patient>().GetByIdAsync(patientId)
            ?? throw new InvalidOperationException($"Patient not found: {patientId}");

        var snapshot = JsonSerializer.Serialize(new
        {
            patient.FirstName,
            patient.LastName,
            patient.Email,
            patient.Phone,
            patient.Address,
            patient.Cedula,
            patient.DateOfBirth
        });

        // Anonimizacion irreversible de PII demografica.
        var anonymizedTag = $"ANON-{patientId.ToString("N")[..8].ToUpperInvariant()}";
        patient.FirstName = anonymizedTag;
        patient.LastName = "[ANONYMIZED]";
        patient.Email = null;
        patient.Phone = null;
        patient.Address = null;
        patient.Cedula = null;
        patient.Notes = $"[ANONYMIZED on {DateTime.UtcNow:O}] Reason: {reason}";
        patient.UpdatedAt = DateTime.UtcNow;
        patient.IsBlocked = true;
        patient.BlockReason = "ARCO_CANCELLATION";
        patient.BlockedAt = DateTime.UtcNow;

        await _unitOfWork.Repository<Patient>().UpdateAsync(patient);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(
            "ARCO_CANCELLATION",
            nameof(Patient),
            patientId.ToString(),
            snapshot,
            $"Patient anonymized | reason={reason} | by={anonymizedByUserId}");
        await LogArcoImmutableAsync("ARCO_CANCELLATION", patientId, patientId, $"reason={reason}", anonymizedByUserId);
    }

    /// <summary>
    /// Derecho de Oposicion (LFPDPPP Art. 27). Registra la oposicion como ConsentRecord revocado.
    /// </summary>
    public async Task RecordOppositionAsync(Guid patientId, string purpose, string reason, Guid? opposedByUserId)
    {
        _accessPolicy.DemandWriteAccess();

        var record = new ConsentRecord
        {
            Id = Guid.NewGuid(),
            SubjectId = patientId,
            SubjectType = nameof(Patient),
            Region = _complianceManager.Settings.Region.ToString(),
            PrivacyNoticeVersion = $"OPPOSITION:{purpose}",
            AcceptedAtUtc = DateTime.UtcNow,
            AcceptedByUserId = opposedByUserId,
            EvidenceHash = Convert.ToBase64String(SHA256.HashData(
                Encoding.UTF8.GetBytes($"OPPOSITION|{patientId:N}|{purpose}|{reason}|{DateTime.UtcNow:O}")))
        };

        await _unitOfWork.Repository<ConsentRecord>().AddAsync(record);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(
            "ARCO_OPPOSITION",
            nameof(Patient),
            patientId.ToString(),
            null,
            $"purpose={purpose} | reason={reason} | by={opposedByUserId}");
        await LogArcoImmutableAsync("ARCO_OPPOSITION", patientId, record.Id, $"purpose={purpose} | reason={reason}", opposedByUserId?.ToString());
    }

    private async Task LogArcoImmutableAsync(string eventType, Guid patientId, Guid entityId, string eventData, string? userIdText)
    {
        _ = Guid.TryParse(userIdText, out var userId);
        await _immutableAuditService.LogEventAsync(new ImmutableAuditLog
        {
            Id = Guid.NewGuid(),
            ActionType = eventType,
            UserId = userId,
            UserName = string.IsNullOrWhiteSpace(userIdText) ? "SYSTEM" : userIdText,
            Module = "PRIVACY_ARCO",
            EntityType = nameof(Patient),
            EntityId = patientId,
            EventData = $"entity={entityId}; {eventData}",
            Timestamp = DateTime.UtcNow
        });
    }

    private static string MapArcoEventType(ArcoRequestType requestType) =>
        requestType switch
        {
            ArcoRequestType.Access => "ARCO_ACCESS",
            ArcoRequestType.Rectification => "ARCO_RECTIFICATION",
            ArcoRequestType.Cancellation => "ARCO_CANCELLATION",
            ArcoRequestType.Opposition => "ARCO_OPPOSITION",
            _ => "ARCO_ACCESS"
        };
}
