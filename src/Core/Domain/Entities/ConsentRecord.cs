using OS.Domain.Common;

namespace OS.Domain.Entities;

public sealed class ConsentRecord : AggregateRoot
{
    public Guid SubjectId { get; set; }
    public string SubjectType { get; set; } = string.Empty;
    public ConsentType ConsentType { get; set; } = ConsentType.MedicalTreatment;
    public string Region { get; set; } = string.Empty;
    public string PrivacyNoticeVersion { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0";
    public DateTime AcceptedAtUtc { get; set; }
    public Guid? AcceptedByUserId { get; set; }
    public string EvidenceHash { get; set; } = string.Empty;
    public string DocumentHash { get; set; } = string.Empty;
    public DateTime? RevokedAtUtc { get; set; }
    public string? RevocationReason { get; set; }

    /// <summary>
    /// Referencia al encuentro clínico asociado (si aplica).
    /// </summary>
    public Guid? ClinicalEncounterId { get; set; }

    /// <summary>
    /// Referencia a la programación quirúrgica asociada (si aplica).
    /// </summary>
    public Guid? SurgeryScheduleId { get; set; }

    public ClinicalEncounter? ClinicalEncounter { get; set; }
    public SurgerySchedule? SurgerySchedule { get; set; }
}
