using OS.Domain.Common;

namespace OS.Domain.Entities;

public class HistoricalRecordSeparation : AggregateRoot
{
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public DateTime RecordCreatedAtUtc { get; set; }
    public DateTime SeparatedAtUtc { get; set; } = DateTime.UtcNow;
    public int RetentionYears { get; set; } = 7;
    public bool AwaitingAdministrativeDecision { get; set; } = true;
    public string SeparationReason { get; set; } = "RETENTION_THRESHOLD";
}
