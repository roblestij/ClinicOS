using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Adjunto asociado a una orden de laboratorio (PDF, imagen, HL7 ORU externo).
/// </summary>
public class LabOrderAttachment : AggregateRoot
{
    public Guid LabOrderId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public string StoragePath { get; set; } = string.Empty;
    public string? SourceSystem { get; set; }
    public LabOrder? LabOrder { get; set; }
}
