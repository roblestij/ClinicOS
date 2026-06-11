using OS.Domain.Interoperability;

namespace OS.Application.Interfaces;

public interface IInteroperabilityGateway
{
    Task<InteropMessageEnvelope> SendHl7V2Async(string messageType, string payload, Guid? patientId = null, CancellationToken cancellationToken = default);
    Task<InteropMessageEnvelope> ExportFhirR4Async(string resourceType, string jsonPayload, Guid? patientId = null, CancellationToken cancellationToken = default);
    Task<InteropMessageEnvelope> ImportFhirR4Async(string jsonPayload, CancellationToken cancellationToken = default);
    Task<DicomStudyReference> RegisterDicomStudyAsync(DicomStudyReference reference, CancellationToken cancellationToken = default);
    Task<string> InvokeRestEndpointAsync(string endpoint, string method, string? body = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InteropMessageEnvelope>> GetPendingMessagesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InteropMessageEnvelope>> GetRecentEnvelopesAsync(int limit = 100, CancellationToken cancellationToken = default);
}
