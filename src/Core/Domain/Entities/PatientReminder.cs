using OS.Domain.Common;

namespace OS.Domain.Entities;

public class PatientReminder : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string ReminderType { get; set; } = string.Empty; // Appointment, Medication, FollowUp, LabResult, Vaccine
    public DateTime ScheduledAt { get; set; }
    public string? Details { get; set; }
    public bool Sent { get; set; }
    public DateTime? SentAt { get; set; }
}
