using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IPatientEngagementService
{
    Task<PatientNotification> SendNotificationAsync(Guid patientId, string type, string message);
    Task<PatientTask> CreateTaskAsync(Guid patientId, string description, DateTime dueDate);
    Task<PatientTask> CompleteTaskAsync(Guid taskId);
    Task<PatientReminder> CreateReminderAsync(Guid patientId, string reminderType, DateTime scheduledAt, string? details = null);
    Task<PatientReminder> SendReminderAsync(Guid reminderId);
    Task<List<PatientNotification>> GetPatientNotificationsAsync(Guid patientId);
    Task<List<PatientTask>> GetPatientTasksAsync(Guid patientId);
    Task<List<PatientReminder>> GetPatientRemindersAsync(Guid patientId);
}
