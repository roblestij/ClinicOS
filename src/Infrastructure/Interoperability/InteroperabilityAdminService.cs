using System.Linq;
using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interoperability;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Interoperability;

public sealed class InteroperabilityAdminService : IInteroperabilityAdminService
{
    private readonly ClinicDbContext _db;
    private readonly IInteroperabilityGateway _gateway;
    private readonly IAuditService _audit;

    public InteroperabilityAdminService(
        ClinicDbContext db,
        IInteroperabilityGateway gateway,
        IAuditService audit)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    }

    public async Task<IReadOnlyList<InteropEndpointConfiguration>> GetConfigurationsAsync(CancellationToken cancellationToken = default)
    {
        var existing = await _db.Set<InteropEndpointConfiguration>()
            .AsNoTracking()
            .OrderBy(c => c.Protocol)
            .ToListAsync(cancellationToken);

        if (existing.Count > 0)
            return existing;

        return InteropProtocols.All.Select(protocol => new InteropEndpointConfiguration
        {
            Protocol = protocol,
            IsEnabled = false
        }).ToList();
    }

    public async Task<InteropEndpointConfiguration> SaveConfigurationAsync(
        InteropEndpointConfiguration configuration,
        Guid performedBy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (string.IsNullOrWhiteSpace(configuration.Protocol))
            throw new ArgumentException("Protocol is required.", nameof(configuration));

        var normalizedProtocol = NormalizeProtocol(configuration.Protocol);
        var stored = await _db.Set<InteropEndpointConfiguration>()
            .FirstOrDefaultAsync(c => c.Protocol == normalizedProtocol, cancellationToken);

        if (stored == null)
        {
            configuration.Protocol = normalizedProtocol;
            configuration.CreatedBy = performedBy;
            _db.Set<InteropEndpointConfiguration>().Add(configuration);
        }
        else
        {
            stored.EndpointUrl = configuration.EndpointUrl?.Trim() ?? string.Empty;
            stored.IsEnabled = configuration.IsEnabled;
            stored.ApplicationEntity = configuration.ApplicationEntity?.Trim();
            stored.SettingsJson = configuration.SettingsJson?.Trim();
            stored.Notes = configuration.Notes?.Trim();
            stored.UpdatedAt = DateTime.UtcNow;
            stored.UpdatedBy = performedBy;
            configuration = stored;
        }

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "CONFIG_SAVED", $"Protocol {normalizedProtocol}", performedBy);
        return configuration;
    }

    public Task<IReadOnlyList<InteropMessageEnvelope>> GetRecentMessagesAsync(
        int limit = 100,
        CancellationToken cancellationToken = default) =>
        _gateway.GetRecentEnvelopesAsync(limit, cancellationToken);

    public Task<IReadOnlyList<InteropMessageEnvelope>> GetPendingMessagesAsync(CancellationToken cancellationToken = default) =>
        _gateway.GetPendingMessagesAsync(cancellationToken);

    public async Task<IReadOnlyList<DicomStudyReference>> GetRecentDicomStudiesAsync(
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        return await _db.Set<DicomStudyReference>()
            .AsNoTracking()
            .OrderByDescending(d => d.CreatedAt)
            .Take(Math.Max(1, limit))
            .ToListAsync(cancellationToken);
    }

    public async Task<InteropMessageEnvelope> RetryPendingMessageAsync(
        Guid messageId,
        Guid performedBy,
        CancellationToken cancellationToken = default)
    {
        var original = await _db.Set<InteropMessageEnvelope>()
            .FirstOrDefaultAsync(message => message.Id == messageId, cancellationToken);

        if (original == null)
            throw new InvalidOperationException("No message found for retry.");

        if (!string.Equals(original.Status, "Pending", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(original.Status, "Queued", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Only pending or queued messages can be retried.");
        }

        InteropMessageEnvelope retryEnvelope;
        switch (original.Protocol)
        {
            case InteropProtocols.Hl7V2:
                retryEnvelope = await _gateway.SendHl7V2Async(original.MessageType, original.Payload, original.PatientId, cancellationToken);
                break;
            case InteropProtocols.FhirR4:
                retryEnvelope = await _gateway.ExportFhirR4Async(original.MessageType, original.Payload, original.PatientId, cancellationToken);
                break;
            case InteropProtocols.RestApi:
                if (string.IsNullOrWhiteSpace(original.CorrelationId))
                    throw new InvalidOperationException("REST endpoint not available for retry.");

                await _gateway.InvokeRestEndpointAsync(original.CorrelationId, original.MessageType, original.Payload, cancellationToken);
                retryEnvelope = original;
                break;
            default:
                throw new InvalidOperationException($"Retry is not supported for protocol {original.Protocol}.");
        }

        original.Status = "Retried";
        original.ProcessedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "RETRY", $"Retry {original.Protocol} {original.MessageType}", performedBy);
        return retryEnvelope;
    }

    public async Task<IReadOnlyList<AuditLog>> GetForensicErrorLogAsync(
        string protocol,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var logs = await _audit.GetAuditLogsAsync("INTEROP", cancellationToken: cancellationToken);
        var normalizedProtocol = protocol?.Trim() ?? string.Empty;

        return logs
            .Where(log =>
                log.Action.Contains(normalizedProtocol, StringComparison.OrdinalIgnoreCase)
                || (log.NewValues?.Contains(normalizedProtocol, StringComparison.OrdinalIgnoreCase) ?? false)
                || (log.OldValues?.Contains(normalizedProtocol, StringComparison.OrdinalIgnoreCase) ?? false)
                || (log.AdditionalInfo?.Contains(normalizedProtocol, StringComparison.OrdinalIgnoreCase) ?? false)
                || (log.EntityId?.Contains(normalizedProtocol, StringComparison.OrdinalIgnoreCase) ?? false))
            .OrderByDescending(log => log.CreatedAt)
            .Take(Math.Max(1, limit))
            .ToList();
    }

    public async Task<InteropMessageEnvelope> TestHl7Async(
        string messageType,
        string payload,
        Guid performedBy,
        CancellationToken cancellationToken = default)
    {
        await EnsureProtocolEnabledAsync(InteropProtocols.Hl7V2, cancellationToken);
        var envelope = await _gateway.SendHl7V2Async(messageType, payload, null, cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "HL7_TEST", messageType, performedBy);
        return envelope;
    }

    public async Task<InteropMessageEnvelope> TestFhirExportAsync(
        string resourceType,
        string jsonPayload,
        Guid performedBy,
        CancellationToken cancellationToken = default)
    {
        await EnsureProtocolEnabledAsync(InteropProtocols.FhirR4, cancellationToken);
        var envelope = await _gateway.ExportFhirR4Async(resourceType, jsonPayload, null, cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "FHIR_EXPORT_TEST", resourceType, performedBy);
        return envelope;
    }

    public async Task<InteropMessageEnvelope> TestFhirImportAsync(
        string jsonPayload,
        Guid performedBy,
        CancellationToken cancellationToken = default)
    {
        await EnsureProtocolEnabledAsync(InteropProtocols.FhirR4, cancellationToken);
        var envelope = await _gateway.ImportFhirR4Async(jsonPayload, cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "FHIR_IMPORT_TEST", "Bundle", performedBy);
        return envelope;
    }

    public async Task<DicomStudyReference> TestDicomRegistrationAsync(
        DicomStudyReference reference,
        Guid performedBy,
        CancellationToken cancellationToken = default)
    {
        await EnsureProtocolEnabledAsync(InteropProtocols.Dicom, cancellationToken);
        var stored = await _gateway.RegisterDicomStudyAsync(reference, cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "DICOM_TEST", stored.StudyInstanceUid, performedBy);
        return stored;
    }

    public async Task<string> TestRestCallAsync(
        string endpoint,
        string method,
        string? body,
        Guid performedBy,
        CancellationToken cancellationToken = default)
    {
        await EnsureProtocolEnabledAsync(InteropProtocols.RestApi, cancellationToken);
        var result = await _gateway.InvokeRestEndpointAsync(endpoint, method, body, cancellationToken);
        await _audit.LogInfoAsync("INTEROP", "REST_TEST", $"{method} {endpoint}", performedBy);
        return result;
    }

    private async Task EnsureProtocolEnabledAsync(string protocol, CancellationToken cancellationToken)
    {
        var config = await _db.Set<InteropEndpointConfiguration>()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Protocol == protocol, cancellationToken);

        if (config is { IsEnabled: false })
            throw new InvalidOperationException($"Interoperability protocol {protocol} is disabled in administration.");
    }

    private static string NormalizeProtocol(string protocol)
    {
        var normalized = protocol.Trim().ToUpperInvariant();
        return normalized switch
        {
            "HL7" or "HL7V2" or "HL7-V2" => InteropProtocols.Hl7V2,
            "FHIR" or "FHIRR4" or "FHIR-R4" => InteropProtocols.FhirR4,
            "DICOM" => InteropProtocols.Dicom,
            "REST" or "RESTAPI" => InteropProtocols.RestApi,
            _ => protocol.Trim()
        };
    }
}
