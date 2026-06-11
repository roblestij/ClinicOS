using OS.Domain.Entities;
using System;
using System.Threading.Tasks;

namespace OS.Application.Interfaces
{
    public interface ISurgicalSchedulingService
    {
        Task<SurgerySchedule> CreateAsync(SurgerySchedule schedule, Guid performedBy);
        Task<SurgerySchedule> EditAsync(SurgerySchedule schedule, Guid performedBy);
        Task CancelAsync(Guid scheduleId, string reason, Guid performedBy);
        Task RescheduleAsync(Guid scheduleId, DateTime newDateTime, Guid performedBy);
        Task AssignOperatingRoomAsync(Guid scheduleId, string operatingRoomNumber, Guid performedBy);
        Task AssignSurgeonAsync(Guid scheduleId, Guid surgeonId, Guid performedBy);
        Task<IEnumerable<SurgerySchedule>> GetSchedulesByDateAsync(DateTime date);
        Task<IEnumerable<SurgerySchedule>> GetSharedAgendaAsync(DateTime from, DateTime to, string? operatingRoom = null);
        Task ConfirmAsync(Guid scheduleId, Guid performedBy);
        Task BeginPreparationAsync(Guid scheduleId, Guid performedBy);
        Task StartProcedureAsync(Guid scheduleId, Guid performedBy);
        Task CompleteAsync(Guid scheduleId, Guid performedBy);
        Task TransitionStatusAsync(Guid scheduleId, string targetStatus, Guid performedBy, string? notes = null);
        Task AssignTeamMemberAsync(Guid scheduleId, string role, Guid personnelId, Guid performedBy);
        Task<OmsSafetyChecklist> CompleteOmsChecklistAsync(OmsSafetyChecklist checklist, Guid performedBy);
        Task TimeOutAsync(Guid scheduleId, Guid performedBy);
        Task SignOutAsync(Guid scheduleId, Guid performedBy);
    }
}
