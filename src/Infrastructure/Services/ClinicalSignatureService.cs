using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public class ClinicalSignatureService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IAuditService _audit;

    public ClinicalSignatureService(ClinicDbContext dbContext, IAuditService audit)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    }

    public async Task<ClinicalEncounter> SignEncounterAsync(Guid encounterId, Guid signedBy, string content)
    {
        var encounter = await _dbContext.ClinicalEncounters.FindAsync(encounterId)
            ?? throw new InvalidOperationException("Encounter not found");

        var hash = ComputeHash(content);
        var signatureData = $"{signedBy}|{DateTime.UtcNow:O}|{hash}";

        encounter.DigitalSignature = signatureData;
        encounter.UpdatedAt = DateTime.UtcNow;
        encounter.UpdatedBy = signedBy;

        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SIGNATURE", "ENCOUNTER_SIGNED", encounterId.ToString(), signedBy);
        return encounter;
    }

    public async Task<MedicalRecord> SignMedicalRecordAsync(Guid medicalRecordId, Guid signedBy, string content)
    {
        var record = await _dbContext.MedicalRecords.FindAsync(medicalRecordId)
            ?? throw new InvalidOperationException("Medical record not found");

        var hash = ComputeHash(content);
        var signatureData = $"{signedBy}|{DateTime.UtcNow:O}|{hash}";

        record.DoctorName = $"SIGNED:{signatureData}";
        record.UpdatedAt = DateTime.UtcNow;
        record.UpdatedBy = signedBy;

        await _dbContext.SaveChangesAsync();
        await _audit.LogInfoAsync("SIGNATURE", "MEDICAL_RECORD_SIGNED", medicalRecordId.ToString(), signedBy);
        return record;
    }

    public async Task<bool> VerifyEncounterSignatureAsync(Guid encounterId, string content)
    {
        var encounter = await _dbContext.ClinicalEncounters.FindAsync(encounterId);
        if (encounter == null || string.IsNullOrEmpty(encounter.DigitalSignature))
            return false;

        var parts = encounter.DigitalSignature.Split('|');
        if (parts.Length < 3)
            return false;

        var storedHash = parts[2];
        var computedHash = ComputeHash(content);

        return storedHash == computedHash;
    }

    public async Task<bool> VerifyMedicalRecordSignatureAsync(Guid medicalRecordId, string content)
    {
        var record = await _dbContext.MedicalRecords.FindAsync(medicalRecordId);
        if (record == null || string.IsNullOrEmpty(record.DoctorName) || !record.DoctorName.StartsWith("SIGNED:"))
            return false;

        var signatureData = record.DoctorName.Substring(7);
        var parts = signatureData.Split('|');
        if (parts.Length < 3)
            return false;

        var storedHash = parts[2];
        var computedHash = ComputeHash(content);

        return storedHash == computedHash;
    }

    public string ComputeHash(string content)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(content);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    public string GetSignatureInfo(string signatureData)
    {
        if (string.IsNullOrEmpty(signatureData))
            return "No signature";

        var parts = signatureData.Split('|');
        if (parts.Length < 3)
            return "Invalid signature format";

        return $"Signed by: {parts[0]} at {parts[1]}";
    }
}
