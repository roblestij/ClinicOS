using OS.Domain.Entities;
using OS.Domain.Interoperability;

namespace OS.Application.Interfaces;

public interface IInteroperabilityAdminService
{
    Task<IReadOnlyList<InteropEndpointConfiguration>> GetConfigurationsAsync(CancellationToken cancellationToken = default);

    Task<InteropEndpointConfiguration> SaveConfigurationAsync(
        InteropEndpointConfiguration configuration,
        Guid performedBy,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InteropMessageEnvelope>> GetRecentMessagesAsync(
        int limit = 100,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InteropMessageEnvelope>> GetPendingMessagesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DicomStudyReference>> GetRecentDicomStudiesAsync(
        int limit = 50,
        CancellationToken cancellationToken = default);

    Task<InteropMessageEnvelope> RetryPendingMessageAsync(Guid messageId, Guid performedBy, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> GetForensicErrorLogAsync(string protocol, int limit = 20, CancellationToken cancellationToken = default);

    Task<InteropMessageEnvelope> TestHl7Async(string messageType, string payload, Guid performedBy, CancellationToken cancellationToken = default);

    Task<InteropMessageEnvelope> TestFhirExportAsync(string resourceType, string jsonPayload, Guid performedBy, CancellationToken cancellationToken = default);

    Task<InteropMessageEnvelope> TestFhirImportAsync(string jsonPayload, Guid performedBy, CancellationToken cancellationToken = default);

    Task<DicomStudyReference> TestDicomRegistrationAsync(DicomStudyReference reference, Guid performedBy, CancellationToken cancellationToken = default);

    Task<string> TestRestCallAsync(string endpoint, string method, string? body, Guid performedBy, CancellationToken cancellationToken = default);
}
