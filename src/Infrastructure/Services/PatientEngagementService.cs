using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Infrastructure.Services;

public class PatientEngagementService : IPatientEngagementService
{
    private readonly IRepository<PatientNotification> _notificationRepository;
    private readonly IRepository<PatientTask> _taskRepository;
    private readonly IRepository<PatientReminder> _reminderRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PatientEngagementService(
        IRepository<PatientNotification> notificationRepository,
        IRepository<PatientTask> taskRepository,
        IRepository<PatientReminder> reminderRepository,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _taskRepository = taskRepository;
        _reminderRepository = reminderRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PatientNotification> SendNotificationAsync(Guid patientId, string type, string message)
    {
        var notification = new PatientNotification
        {
            PatientId = patientId,
            Type = type,
            Message = message,
            SentAt = DateTime.UtcNow,
            Status = "Sent"
        };

        await _notificationRepository.AddAsync(notification);
        await _unitOfWork.SaveChangesAsync();
        return notification;
    }

    public async Task<PatientTask> CreateTaskAsync(Guid patientId, string description, DateTime dueDate)
    {
        var task = new PatientTask
        {
            PatientId = patientId,
            Description = description,
            DueDate = dueDate,
            Completed = false
        };

        await _taskRepository.AddAsync(task);
        await _unitOfWork.SaveChangesAsync();
        return task;
    }

    public async Task<PatientTask> CompleteTaskAsync(Guid taskId)
    {
        var task = await _taskRepository.GetByIdAsync(taskId);
        if (task == null)
            throw new InvalidOperationException("Task not found");

        task.Completed = true;
        task.CompletedAt = DateTime.UtcNow;

        await _taskRepository.UpdateAsync(task);
        await _unitOfWork.SaveChangesAsync();
        return task;
    }

    public async Task<PatientReminder> CreateReminderAsync(Guid patientId, string reminderType, DateTime scheduledAt, string? details = null)
    {
        var reminder = new PatientReminder
        {
            PatientId = patientId,
            ReminderType = reminderType,
            ScheduledAt = scheduledAt,
            Details = details,
            Sent = false
        };

        await _reminderRepository.AddAsync(reminder);
        await _unitOfWork.SaveChangesAsync();
        return reminder;
    }

    public async Task<PatientReminder> SendReminderAsync(Guid reminderId)
    {
        var reminder = await _reminderRepository.GetByIdAsync(reminderId);
        if (reminder == null)
            throw new InvalidOperationException("Reminder not found");

        reminder.Sent = true;
        reminder.SentAt = DateTime.UtcNow;

        await _reminderRepository.UpdateAsync(reminder);
        await _unitOfWork.SaveChangesAsync();
        return reminder;
    }

    public async Task<List<PatientNotification>> GetPatientNotificationsAsync(Guid patientId)
    {
        var notifications = await _notificationRepository.FindAsync(n => n.PatientId == patientId);
        return notifications.OrderByDescending(n => n.SentAt).ToList();
    }

    public async Task<List<PatientTask>> GetPatientTasksAsync(Guid patientId)
    {
        var tasks = await _taskRepository.FindAsync(t => t.PatientId == patientId);
        return tasks.OrderByDescending(t => t.DueDate).ToList();
    }

    public async Task<List<PatientReminder>> GetPatientRemindersAsync(Guid patientId)
    {
        var reminders = await _reminderRepository.FindAsync(r => r.PatientId == patientId);
        return reminders.OrderByDescending(r => r.ScheduledAt).ToList();
    }
}
