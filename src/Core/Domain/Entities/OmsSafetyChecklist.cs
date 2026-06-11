using OS.Domain.Common;

namespace OS.Domain.Entities;

public class OmsSafetyChecklist : AggregateRoot
{
    public Guid SurgeryScheduleId { get; set; }
    public string Phase { get; set; } = string.Empty;
    public bool PatientIdentityConfirmed { get; set; }
    public bool SiteMarked { get; set; }
    public bool AnesthesiaSafetyCheck { get; set; }
    public bool AnticipatedCriticalEvents { get; set; }
    public bool TeamIntroduced { get; set; }
    public bool ProphylacticAntibioticsGiven { get; set; }
    public bool EssentialImagingReviewed { get; set; }
    public bool InstrumentSpongeNeedleCountsCorrect { get; set; }
    public bool SpecimenLabeled { get; set; }
    public bool EquipmentProblemsAddressed { get; set; }
    public string? Notes { get; set; }
    public Guid CompletedBy { get; set; }
    public DateTime CompletedAtUtc { get; set; }
    public SurgerySchedule? SurgerySchedule { get; set; }
}

public static class OmsChecklistPhases
{
    public const string BeforeAnesthesia = "BEFORE_ANESTHESIA";
    public const string BeforeIncision = "BEFORE_INCISION";
    public const string BeforePatientLeaves = "BEFORE_PATIENT_LEAVES";
}
