using OS.Domain.Common;

namespace OS.Domain.Entities;

public class SurgeryScheduleTeamMember : AggregateRoot
{
    public Guid SurgeryScheduleId { get; set; }
    public string Role { get; set; } = string.Empty;
    public Guid PersonnelId { get; set; }
    public SurgerySchedule? SurgerySchedule { get; set; }
}

public static class SurgeryTeamRoles
{
    public const string OperatingRoom = "OPERATING_ROOM";
    public const string Surgeon = "SURGEON";
    public const string Assistant = "ASSISTANT";
    public const string Anesthesiologist = "ANESTHESIOLOGIST";
    public const string Scrub = "SCRUB";
    public const string Circulating = "CIRCULATING";
}
