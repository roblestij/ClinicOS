namespace OS.Application.Interfaces;

public interface IComplianceEvidenceService
{
    Task<ComplianceEvidenceReport> ValidateOperationalComplianceAsync(CancellationToken cancellationToken = default);
}

public sealed class ComplianceEvidenceReport
{
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public bool Nom004ClinicalRecordIntegrity { get; set; }
    public bool Nom004Traceability { get; set; }
    public bool Nom004DocumentConservation { get; set; }
    public bool LfpdpppConsentRecorded { get; set; }
    public bool LfpdpppPrivacyControls { get; set; }
    public bool ArcoAccessSupported { get; set; }
    public bool ArcoRectificationSupported { get; set; }
    public bool ArcoCancellationSupported { get; set; }
    public bool ArcoOppositionSupported { get; set; }
    public bool HipaaLeastPrivilege { get; set; }
    public bool HipaaAuditTrail { get; set; }
    public bool HipaaPhiProtection { get; set; }
    public bool HipaaControlledAccess { get; set; }
    public bool AllRequirementsMet { get; set; }
}
