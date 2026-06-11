using OS.Domain.Common;

namespace OS.Domain.Entities;

public class OutcomeSeries : AggregateRoot
{
    public Guid PatientId { get; set; }
    public Guid OutcomeMeasureId { get; set; }
    public decimal Value { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public Guid? RecordedBy { get; set; }
}
