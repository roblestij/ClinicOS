using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Interoperability;
using OS.Infrastructure.Data;
using System.Text.Json;

namespace OS.Infrastructure.Interoperability;

/// <summary>
/// Capa de interoperabilidad aislada del Clinical Core.
/// </summary>
public sealed class InteroperabilityGateway : IInteroperabilityGateway
{
    private readonly ClinicDbContext _db;
    private readonly IAuditService _audit;

    public InteroperabilityGateway(ClinicDbContext db, IAuditService audit)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    }

    public async Task<InteropMessageEnvelope> SendHl7V2Async(string messageType, string payload, Guid? patientId = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(messageType))
            throw new ArgumentException("HL7 message type is required.", nameof(messageType));
        if (string.IsNullOrWhiteSpace(payload) || !payload.Contains("MSH", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid HL7 payload.", nameof(payload));

        var envelope = new InteropMessageEnvelope
        {
            Protocol = InteropProtocols.Hl7V2,
            MessageType = messageType,
            Payload = payload,
            PatientId = patientId,
            Direction = "Outbound",
            Status = "Queued"
        };
        _db.Set<InteropMessageEnvelope>().Add(envelope);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "HL7_OUT", $"HL7 v2 {messageType} queued", patientId);
        return envelope;
    }

    public async Task<InteropMessageEnvelope> ExportFhirR4Async(string resourceType, string jsonPayload, Guid? patientId = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
            throw new ArgumentException("FHIR resource type is required.", nameof(resourceType));
        ValidateFhirPayload(jsonPayload);

        var envelope = new InteropMessageEnvelope
        {
            Protocol = InteropProtocols.FhirR4,
            MessageType = resourceType,
            Payload = jsonPayload,
            PatientId = patientId,
            Direction = "Outbound",
            Status = "Exported",
            ProcessedAt = DateTime.UtcNow
        };
        _db.Set<InteropMessageEnvelope>().Add(envelope);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "FHIR_EXPORT", $"FHIR R4 {resourceType} exported", patientId);
        return envelope;
    }

    public async Task<InteropMessageEnvelope> ImportFhirR4Async(string jsonPayload, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jsonPayload))
            throw new ArgumentException("FHIR payload is required.", nameof(jsonPayload));
        ValidateFhirPayload(jsonPayload);

        var envelope = new InteropMessageEnvelope
        {
            Protocol = InteropProtocols.FhirR4,
            MessageType = "Bundle",
            Payload = jsonPayload,
            Direction = "Inbound",
            Status = "Imported",
            ProcessedAt = DateTime.UtcNow
        };
        _db.Set<InteropMessageEnvelope>().Add(envelope);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "FHIR_IMPORT", "FHIR R4 bundle imported", null);
        return envelope;
    }

    public async Task<DicomStudyReference> RegisterDicomStudyAsync(DicomStudyReference reference, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reference);
        if (string.IsNullOrWhiteSpace(reference.StudyInstanceUid))
            throw new ArgumentException("StudyInstanceUid is required.", nameof(reference));

        _db.Set<DicomStudyReference>().Add(reference);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "DICOM_REGISTER", $"DICOM study {reference.StudyInstanceUid}", reference.PatientId);
        return reference;
    }

    public async Task<string> InvokeRestEndpointAsync(string endpoint, string method, string? body = null, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out _))
            throw new ArgumentException("Invalid REST endpoint.", nameof(endpoint));
        if (string.IsNullOrWhiteSpace(method))
            throw new ArgumentException("HTTP method is required.", nameof(method));

        var normalizedMethod = method.Trim().ToUpperInvariant();
        var allowedMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "GET", "POST", "PUT", "PATCH", "DELETE" };
        if (!allowedMethods.Contains(normalizedMethod))
            throw new ArgumentException("Unsupported HTTP method.", nameof(method));

        var envelope = new InteropMessageEnvelope
        {
            Protocol = InteropProtocols.RestApi,
            MessageType = normalizedMethod,
            Payload = body ?? string.Empty,
            Direction = "Outbound",
            Status = "Simulated",
            CorrelationId = endpoint,
            ProcessedAt = DateTime.UtcNow
        };
        _db.Set<InteropMessageEnvelope>().Add(envelope);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "REST_CALL", $"{normalizedMethod} {endpoint}", null);
        return $"REST {normalizedMethod} {endpoint} accepted (interop layer; wire-up external HTTP in productization).";
    }

    public async Task<IReadOnlyList<InteropMessageEnvelope>> GetPendingMessagesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Set<InteropMessageEnvelope>()
            .Where(m => m.Status == "Pending" || m.Status == "Queued")
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InteropMessageEnvelope>> GetRecentEnvelopesAsync(int limit = 100, CancellationToken cancellationToken = default)
    {
        return await _db.Set<InteropMessageEnvelope>()
            .AsNoTracking()
            .OrderByDescending(m => m.CreatedAt)
            .Take(Math.Max(1, limit))
            .ToListAsync(cancellationToken);
    }

    private static void ValidateFhirPayload(string jsonPayload)
    {
        if (string.IsNullOrWhiteSpace(jsonPayload))
            throw new ArgumentException("FHIR payload is required.", nameof(jsonPayload));

        using var document = JsonDocument.Parse(jsonPayload);
        if (!document.RootElement.TryGetProperty("resourceType", out _))
            throw new ArgumentException("FHIR payload must include resourceType.", nameof(jsonPayload));
    }
}
