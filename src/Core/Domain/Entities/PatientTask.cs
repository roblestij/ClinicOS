using OS.Domain.Common;

namespace OS.Domain.Entities;

public class PatientTask : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public bool Completed { get; set; }
    public DateTime? CompletedAt { get; set; }
}
