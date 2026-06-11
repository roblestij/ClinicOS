using System.Linq;
using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public class SurgicalSchedulingService : ISurgicalSchedulingService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IAuditService _audit;

    public SurgicalSchedulingService(ClinicDbContext dbContext, IAuditService audit)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    }

    public async Task<SurgerySchedule> CreateAsync(SurgerySchedule schedule, Guid performedBy)
    {
        schedule.ValidateForScheduling();
        if (string.IsNullOrWhiteSpace(schedule.Status))
            schedule.Status = SurgicalWorkflowStatus.Programada;

        await ValidateNoConflictsAsync(schedule);

        _dbContext.SurgerySchedules.Add(schedule);
        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SURGERY", "SCHEDULE_CREATED", schedule.Id.ToString(), performedBy);
        return schedule;
    }

    public async Task<SurgerySchedule> EditAsync(SurgerySchedule schedule, Guid performedBy)
    {
        var existing = await _dbContext.SurgerySchedules.FindAsync(schedule.Id)
            ?? throw new InvalidOperationException("Schedule not found");
        existing.ScheduledDateTime = schedule.ScheduledDateTime;
        existing.OperatingRoomNumber = schedule.OperatingRoomNumber;
        existing.PreoperativeNotes = schedule.PreoperativeNotes;
        existing.ValidateForScheduling();
        await ValidateNoConflictsAsync(existing);
        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SURGERY", "SCHEDULE_EDITED", existing.Id.ToString(), performedBy);
        return existing;
    }

    public async Task CancelAsync(Guid scheduleId, string reason, Guid performedBy)
    {
        var existing = await _dbContext.SurgerySchedules.FindAsync(scheduleId)
            ?? throw new InvalidOperationException("Schedule not found");
        existing.CancelSurgery(reason);
        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SURGERY", "SCHEDULE_CANCELLED", scheduleId.ToString(), performedBy);
    }

    public async Task RescheduleAsync(Guid scheduleId, DateTime newDateTime, Guid performedBy)
    {
        var existing = await _dbContext.SurgerySchedules.FindAsync(scheduleId)
            ?? throw new InvalidOperationException("Schedule not found");
        existing.PostponeSurgery(newDateTime, "Rescheduled");
        await ValidateNoConflictsAsync(existing);
        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SURGERY", "SCHEDULE_RESCHEDULED", scheduleId.ToString(), performedBy);
    }

    public async Task AssignOperatingRoomAsync(Guid scheduleId, string operatingRoomNumber, Guid performedBy)
    {
        var existing = await _dbContext.SurgerySchedules.FindAsync(scheduleId)
            ?? throw new InvalidOperationException("Schedule not found");
        existing.OperatingRoomNumber = operatingRoomNumber;
        existing.ValidateForScheduling();
        await ValidateNoConflictsAsync(existing);
        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SURGERY", "OR_ASSIGNED", scheduleId.ToString(), performedBy);
    }

    public async Task AssignSurgeonAsync(Guid scheduleId, Guid surgeonId, Guid performedBy)
    {
        var existing = await _dbContext.SurgerySchedules.FindAsync(scheduleId)
            ?? throw new InvalidOperationException("Schedule not found");
        existing.SurgeonId = surgeonId;
        existing.ValidateForScheduling();
        await ValidateNoConflictsAsync(existing);
        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SURGERY", "SURGEON_ASSIGNED", scheduleId.ToString(), performedBy);
    }

    public async Task<IEnumerable<SurgerySchedule>> GetSchedulesByDateAsync(DateTime date)
    {
        var start = date.Date;
        var end = start.AddDays(1);
        return await _dbContext.SurgerySchedules
            .Where(s => s.ScheduledDateTime >= start && s.ScheduledDateTime < end && !SurgicalWorkflowStatus.IsTerminal(s.Status))
            .OrderBy(s => s.ScheduledDateTime)
            .ToListAsync();
    }

    public async Task<IEnumerable<SurgerySchedule>> GetSharedAgendaAsync(DateTime from, DateTime to, string? operatingRoom = null)
    {
        var query = _dbContext.SurgerySchedules
            .Where(s => s.ScheduledDateTime >= from && s.ScheduledDateTime < to && !SurgicalWorkflowStatus.IsTerminal(s.Status));

        if (!string.IsNullOrWhiteSpace(operatingRoom))
            query = query.Where(s => s.OperatingRoomNumber == operatingRoom);

        return await query.OrderBy(s => s.ScheduledDateTime).ToListAsync();
    }

    public Task ConfirmAsync(Guid scheduleId, Guid performedBy) =>
        TransitionStatusAsync(scheduleId, SurgicalWorkflowStatus.Confirmada, performedBy);

    public Task BeginPreparationAsync(Guid scheduleId, Guid performedBy) =>
        TransitionStatusAsync(scheduleId, SurgicalWorkflowStatus.Preparacion, performedBy);

    public Task StartProcedureAsync(Guid scheduleId, Guid performedBy) =>
        TransitionStatusAsync(scheduleId, SurgicalWorkflowStatus.Procedimiento, performedBy);

    public Task TimeOutAsync(Guid scheduleId, Guid performedBy) =>
        TransitionStatusAsync(scheduleId, SurgicalWorkflowStatus.TimeOut, performedBy);

    public Task SignOutAsync(Guid scheduleId, Guid performedBy) =>
        TransitionStatusAsync(scheduleId, SurgicalWorkflowStatus.SignOut, performedBy);

    public async Task AssignTeamMemberAsync(Guid scheduleId, string role, Guid personnelId, Guid performedBy)
    {
        var schedule = await _dbContext.SurgerySchedules.FindAsync(scheduleId)
            ?? throw new InvalidOperationException("Schedule not found");

        var member = await _dbContext.Set<SurgeryScheduleTeamMember>()
            .FirstOrDefaultAsync(m => m.SurgeryScheduleId == scheduleId && m.Role == role);

        if (member is null)
        {
            member = new SurgeryScheduleTeamMember
            {
                SurgeryScheduleId = scheduleId,
                Role = role,
                PersonnelId = personnelId
            };
            _dbContext.Set<SurgeryScheduleTeamMember>().Add(member);
        }
        else
        {
            member.PersonnelId = personnelId;
            member.UpdatedAt = DateTime.UtcNow;
        }

        switch (role)
        {
            case SurgeryTeamRoles.Surgeon:
                schedule.SurgeonId = personnelId;
                break;
            case SurgeryTeamRoles.Anesthesiologist:
                schedule.AnesthesiologistId = personnelId;
                break;
            case SurgeryTeamRoles.OperatingRoom:
                schedule.OperatingRoomNumber = personnelId.ToString("N")[..8];
                break;
        }

        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SURGERY", "TEAM_ASSIGNED", $"{scheduleId}:{role}", performedBy);
    }

    public async Task<OmsSafetyChecklist> CompleteOmsChecklistAsync(OmsSafetyChecklist checklist, Guid performedBy)
    {
        ArgumentNullException.ThrowIfNull(checklist);
        checklist.CompletedBy = performedBy;
        checklist.CompletedAtUtc = DateTime.UtcNow;
        _dbContext.Set<OmsSafetyChecklist>().Add(checklist);

        var schedule = await _dbContext.SurgerySchedules.FindAsync(checklist.SurgeryScheduleId)
            ?? throw new InvalidOperationException("Schedule not found");

        switch (checklist.Phase)
        {
            case OmsChecklistPhases.BeforeAnesthesia:
                schedule.BeginPreparation();
                break;
            case OmsChecklistPhases.BeforeIncision:
                schedule.PerformTimeOut();
                break;
            case OmsChecklistPhases.BeforePatientLeaves:
                schedule.PerformSignOut();
                break;
        }

        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SURGERY", "OMS_CHECKLIST", $"{checklist.SurgeryScheduleId}:{checklist.Phase}", performedBy);
        return checklist;
    }

    public Task CompleteAsync(Guid scheduleId, Guid performedBy) =>
        TransitionStatusAsync(scheduleId, SurgicalWorkflowStatus.Finalizada, performedBy);

    public async Task TransitionStatusAsync(Guid scheduleId, string targetStatus, Guid performedBy, string? notes = null)
    {
        var existing = await _dbContext.SurgerySchedules.FindAsync(scheduleId)
            ?? throw new InvalidOperationException("Schedule not found");

        ValidateStatusTransition(existing, targetStatus);

        switch (targetStatus)
        {
            case var s when s == SurgicalWorkflowStatus.Confirmada:
                existing.ConfirmSurgery();
                break;
            case var s when s == SurgicalWorkflowStatus.Preparacion || s == SurgicalWorkflowStatus.EnPreparacion:
                existing.BeginPreparation();
                break;
            case var s when s == SurgicalWorkflowStatus.TimeOut:
                existing.PerformTimeOut();
                break;
            case var s when s == SurgicalWorkflowStatus.Procedimiento || s == SurgicalWorkflowStatus.EnProcedimiento:
                existing.ValidateBeforeProcedureStart();
                existing.StartSurgery();
                break;
            case var s when s == SurgicalWorkflowStatus.SignOut:
                existing.PerformSignOut();
                break;
            case var s when s == SurgicalWorkflowStatus.Finalizada:
                await ValidateCompletionRequirements(existing);
                existing.CompleteSurgery();
                break;
            case var s when s == SurgicalWorkflowStatus.Cancelada:
                existing.CancelSurgery(notes ?? "Cancelled");
                break;
            case var s when s == SurgicalWorkflowStatus.Programada:
                existing.Status = SurgicalWorkflowStatus.Programada;
                existing.UpdatedAt = DateTime.UtcNow;
                break;
            default:
                throw new ArgumentException($"Unsupported surgical status: {targetStatus}", nameof(targetStatus));
        }

        if (!string.IsNullOrWhiteSpace(notes))
            existing.PreoperativeNotes = string.IsNullOrWhiteSpace(existing.PreoperativeNotes) ? notes : $"{existing.PreoperativeNotes}\n{notes}";

        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SURGERY", "STATUS_TRANSITION", $"{scheduleId}:{targetStatus}", performedBy);
    }

    private void ValidateStatusTransition(SurgerySchedule schedule, string targetStatus)
    {
        var currentStatus = schedule.Status;
        var validTransitions = new Dictionary<string, HashSet<string>>
        {
            { SurgicalWorkflowStatus.Programada, new() { SurgicalWorkflowStatus.Confirmada, SurgicalWorkflowStatus.Cancelada } },
            { SurgicalWorkflowStatus.Confirmada, new() { SurgicalWorkflowStatus.Preparacion, SurgicalWorkflowStatus.Cancelada } },
            { SurgicalWorkflowStatus.Preparacion, new() { SurgicalWorkflowStatus.TimeOut, SurgicalWorkflowStatus.Procedimiento, SurgicalWorkflowStatus.Cancelada } },
            { SurgicalWorkflowStatus.TimeOut, new() { SurgicalWorkflowStatus.TimeOut, SurgicalWorkflowStatus.Procedimiento, SurgicalWorkflowStatus.Cancelada } },
            { SurgicalWorkflowStatus.Procedimiento, new() { SurgicalWorkflowStatus.SignOut, SurgicalWorkflowStatus.Finalizada, SurgicalWorkflowStatus.Cancelada } },
            { SurgicalWorkflowStatus.SignOut, new() { SurgicalWorkflowStatus.SignOut, SurgicalWorkflowStatus.Finalizada, SurgicalWorkflowStatus.Cancelada } },
            { SurgicalWorkflowStatus.Finalizada, new HashSet<string>() },
            { SurgicalWorkflowStatus.Cancelada, new HashSet<string>() }
        };

        if (!validTransitions.TryGetValue(currentStatus, out var allowed) || !allowed.Contains(targetStatus))
        {
            throw new InvalidOperationException($"Invalid status transition from {currentStatus} to {targetStatus}");
        }
    }

    private async Task ValidateCompletionRequirements(SurgerySchedule schedule)
    {
        if (schedule == null)
            throw new ArgumentNullException(nameof(schedule));

        var checklists = await _dbContext.Set<OmsSafetyChecklist>()
            .Where(c => c.SurgeryScheduleId == schedule.Id)
            .ToListAsync();

        if (checklists.Any())
        {
            var requiredPhases = new[] { OmsChecklistPhases.BeforeAnesthesia, OmsChecklistPhases.BeforeIncision, OmsChecklistPhases.BeforePatientLeaves };
            var completedPhases = checklists.Select(c => c.Phase).ToHashSet();

            foreach (var phase in requiredPhases)
            {
                if (!completedPhases.Contains(phase))
                    throw new InvalidOperationException($"Cannot complete surgery: OMS checklist phase {phase} not completed");
            }
        }

        var teamMembers = await _dbContext.Set<SurgeryScheduleTeamMember>()
            .Where(m => m.SurgeryScheduleId == schedule.Id)
            .Select(m => m.Role)
            .ToListAsync();

        var assignedRoles = teamMembers.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (schedule.SurgeonId == Guid.Empty && !assignedRoles.Contains(SurgeryTeamRoles.Surgeon))
            throw new InvalidOperationException("Cannot complete surgery: A primary surgeon must be assigned.");

        var anesthesiologistRequired = checklists.Any() || schedule.AnesthesiologistId != null || assignedRoles.Contains(SurgeryTeamRoles.Anesthesiologist);
        if (anesthesiologistRequired &&
            (schedule.AnesthesiologistId == null || schedule.AnesthesiologistId == Guid.Empty) &&
            !assignedRoles.Contains(SurgeryTeamRoles.Anesthesiologist))
        {
            throw new InvalidOperationException("Cannot complete surgery: An anesthesiologist must be assigned.");
        }
    }

    private async Task ValidateNoConflictsAsync(SurgerySchedule schedule)
    {
        var windowMinutes = 120;
        var windowStart = schedule.ScheduledDateTime.AddMinutes(-windowMinutes);
        var windowEnd = schedule.ScheduledDateTime.AddMinutes(windowMinutes);

        var conflictsRoom = await _dbContext.SurgerySchedules
            .Where(s => s.Id != schedule.Id && s.OperatingRoomNumber == schedule.OperatingRoomNumber && !SurgicalWorkflowStatus.IsTerminal(s.Status))
            .AnyAsync(s => s.ScheduledDateTime >= windowStart && s.ScheduledDateTime <= windowEnd);

        if (conflictsRoom)
            throw new InvalidOperationException("Operating room conflict detected for the scheduled time.");

        var conflictsSurgeon = await _dbContext.SurgerySchedules
            .Where(s => s.Id != schedule.Id && s.SurgeonId == schedule.SurgeonId && !SurgicalWorkflowStatus.IsTerminal(s.Status))
            .AnyAsync(s => s.ScheduledDateTime >= windowStart && s.ScheduledDateTime <= windowEnd);

        if (conflictsSurgeon)
            throw new InvalidOperationException("Surgeon conflict detected for the scheduled time.");
    }
}
