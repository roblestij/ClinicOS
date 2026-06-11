using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public sealed class AppointmentService : IAppointmentService
{
    private readonly ClinicDbContext _db;
    private readonly IAuditService _audit;

    public AppointmentService(ClinicDbContext db, IAuditService audit)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    }

    public async Task<IReadOnlyList<Appointment>> GetAgendaAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        return await _db.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .Where(a => a.AppointmentDate >= fromUtc && a.AppointmentDate <= toUtc)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Appointment>> GetHistoryByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        return await _db.Appointments
            .AsNoTracking()
            .Include(a => a.Doctor)
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<Appointment> ScheduleAsync(Appointment appointment, Guid performedBy, CancellationToken cancellationToken = default)
    {
        if (appointment.PatientId == Guid.Empty)
            throw new ArgumentException("La cita requiere paciente.", nameof(appointment));
        if (appointment.DoctorId == Guid.Empty)
            throw new ArgumentException("La cita requiere profesional asignado.", nameof(appointment));
        if (appointment.DurationMinutes <= 0)
            throw new ArgumentException("La duración de la cita debe ser mayor a cero.", nameof(appointment));

        appointment.Id = appointment.Id == Guid.Empty ? Guid.NewGuid() : appointment.Id;
        appointment.Status = AppointmentStatus.Scheduled;
        appointment.CreatedAt = DateTime.UtcNow;
        appointment.CreatedBy = performedBy;
        appointment.UpdatedAt = DateTime.UtcNow;
        appointment.UpdatedBy = performedBy;

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("APPOINTMENTS", "APPOINTMENT_SCHEDULED", $"Cita programada: {appointment.Id}", performedBy);
        return appointment;
    }

    public async Task<Appointment> RescheduleAsync(Guid appointmentId, DateTime newDateUtc, Guid performedBy, CancellationToken cancellationToken = default)
    {
        var appointment = await LoadAsync(appointmentId, cancellationToken);
        if (appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.Completed)
            throw new InvalidOperationException("No se puede reagendar una cita cancelada o completada.");

        appointment.AppointmentDate = newDateUtc;
        appointment.Status = AppointmentStatus.Scheduled;
        appointment.UpdatedAt = DateTime.UtcNow;
        appointment.UpdatedBy = performedBy;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("APPOINTMENTS", "APPOINTMENT_RESCHEDULED", $"Cita reagendada: {appointment.Id}", performedBy);
        return appointment;
    }

    public async Task<Appointment> CancelAsync(Guid appointmentId, string reason, Guid performedBy, CancellationToken cancellationToken = default)
    {
        var appointment = await LoadAsync(appointmentId, cancellationToken);
        appointment.Status = AppointmentStatus.Cancelled;
        appointment.Notes = string.IsNullOrWhiteSpace(reason) ? appointment.Notes : $"{appointment.Notes}\nCancelación: {reason}".Trim();
        appointment.UpdatedAt = DateTime.UtcNow;
        appointment.UpdatedBy = performedBy;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogWarningAsync("APPOINTMENTS", "APPOINTMENT_CANCELLED", $"Cita cancelada: {appointment.Id}. {reason}", performedBy);
        return appointment;
    }

    public async Task<Appointment> CompleteAsync(Guid appointmentId, Guid performedBy, CancellationToken cancellationToken = default)
    {
        var appointment = await LoadAsync(appointmentId, cancellationToken);
        appointment.Status = AppointmentStatus.Completed;
        appointment.UpdatedAt = DateTime.UtcNow;
        appointment.UpdatedBy = performedBy;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("APPOINTMENTS", "APPOINTMENT_COMPLETED", $"Cita completada: {appointment.Id}", performedBy);
        return appointment;
    }

    private async Task<Appointment> LoadAsync(Guid appointmentId, CancellationToken cancellationToken)
    {
        return await _db.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken)
            ?? throw new InvalidOperationException($"No existe la cita {appointmentId}.");
    }
}
