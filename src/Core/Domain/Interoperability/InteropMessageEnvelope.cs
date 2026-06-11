using OS.Domain.Common;

namespace OS.Domain.Interoperability;

/// <summary>
/// Sobre de mensaje para intercambio externo sin acoplar entidades del Clinical Core.
/// </summary>
public class InteropMessageEnvelope : AggregateRoot
{
    public string Protocol { get; set; } = InteropProtocols.Hl7V2;
    public string MessageType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
    public Guid? PatientId { get; set; }
    public string Direction { get; set; } = "Outbound";
    public string Status { get; set; } = "Pending";
    public DateTime? ProcessedAt { get; set; }
    public string? ErrorMessage { get; set; }
}
