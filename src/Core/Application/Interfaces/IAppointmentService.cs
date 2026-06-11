using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IAppointmentService
{
    Task<IReadOnlyList<Appointment>> GetAgendaAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Appointment>> GetHistoryByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<Appointment> ScheduleAsync(Appointment appointment, Guid performedBy, CancellationToken cancellationToken = default);
    Task<Appointment> RescheduleAsync(Guid appointmentId, DateTime newDateUtc, Guid performedBy, CancellationToken cancellationToken = default);
    Task<Appointment> CancelAsync(Guid appointmentId, string reason, Guid performedBy, CancellationToken cancellationToken = default);
    Task<Appointment> CompleteAsync(Guid appointmentId, Guid performedBy, CancellationToken cancellationToken = default);
}
