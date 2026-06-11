using OS.Domain.Common;

namespace OS.Domain.Entities;

public class PatientNotification : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string Type { get; set; } = string.Empty; // AppointmentReminder, FollowUpPending, ResultAvailable, VaccineDue, ControlOverdue
    public string Message { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Pending"; // Pending, Sent, Delivered, Failed
}
