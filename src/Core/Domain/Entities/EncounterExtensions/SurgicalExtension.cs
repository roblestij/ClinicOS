using System;
using OS.Domain.Common;

namespace OS.Domain.Entities.EncounterExtensions;

public class SurgicalExtension : EncounterExtension
{
    public Guid ProcedureId { get; set; }
    public Guid OperatingRoomId { get; set; }
    public DateTime ScheduledAt { get; set; }
    public string SurgicalTeamJson { get; set; } = string.Empty;
    public string ProcedureStatus { get; set; } = "Scheduled";
}
