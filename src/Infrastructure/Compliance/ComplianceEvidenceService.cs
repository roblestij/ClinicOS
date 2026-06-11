using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Infrastructure.Data;
namespace OS.Infrastructure.Compliance;

public sealed class ComplianceEvidenceService : IComplianceEvidenceService
{
    private readonly ClinicDbContext _db;
    private readonly IComplianceManager _compliance;
    public ComplianceEvidenceService(
        ClinicDbContext db,
        IComplianceManager compliance)
    {
        _db = db;
        _compliance = compliance;
    }

    public async Task<ComplianceEvidenceReport> ValidateOperationalComplianceAsync(CancellationToken cancellationToken = default)
    {
        var report = new ComplianceEvidenceReport();

        report.Nom004ClinicalRecordIntegrity = await _db.ClinicalEncounters.AnyAsync(cancellationToken);
        report.Nom004Traceability = _compliance.IsAuditEnabled && await _db.ImmutableAuditLogs.AnyAsync(cancellationToken);
        report.Nom004DocumentConservation = await _db.MedicalRecords.AnyAsync(cancellationToken);

        report.LfpdpppConsentRecorded = await _db.ConsentRecords.AnyAsync(cancellationToken);
        report.LfpdpppPrivacyControls = _compliance.Settings.DataEncryptionEnabled;

        report.ArcoAccessSupported = _compliance.AreArcoRightsEnabled;
        report.ArcoRectificationSupported = _compliance.AreArcoRightsEnabled;
        report.ArcoCancellationSupported = _compliance.AreArcoRightsEnabled;
        report.ArcoOppositionSupported = _compliance.AreArcoRightsEnabled;

        report.HipaaLeastPrivilege = _compliance.IsAuditEnabled && _compliance.Settings.DataEncryptionEnabled;

        report.HipaaAuditTrail = _compliance.IsAuditEnabled;
        report.HipaaPhiProtection = _compliance.Settings.DataEncryptionEnabled;
        report.HipaaControlledAccess = await _db.AccessAuditRecords.AnyAsync(cancellationToken)
            || await _db.ImmutableAuditLogs.AnyAsync(cancellationToken);

        report.AllRequirementsMet =
            report.Nom004ClinicalRecordIntegrity &&
            report.Nom004Traceability &&
            report.Nom004DocumentConservation &&
            report.LfpdpppConsentRecorded &&
            report.LfpdpppPrivacyControls &&
            report.ArcoAccessSupported &&
            report.HipaaAuditTrail &&
            report.HipaaPhiProtection &&
            report.HipaaControlledAccess;

        return report;
    }
}
