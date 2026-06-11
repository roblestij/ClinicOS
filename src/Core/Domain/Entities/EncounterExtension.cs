using OS.Domain.Common;

namespace OS.Domain.Entities;

public class EncounterExtension : AggregateRoot
{
    public Guid EncounterId { get; set; }
    public string ExtensionType { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty; // serialized extension data
}
