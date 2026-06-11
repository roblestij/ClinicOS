using OS.Domain.Common;
using System;
using System.Collections.Generic;

namespace OS.Domain.Entities;

public class ClinicalEncounter : AggregateRoot
{
    public Guid PatientId { get; set; }
    public Guid ProviderId { get; set; }
    public Guid SpecialtyProfileId { get; set; }

    public string EncounterType { get; set; } = string.Empty;

    public DateTime? ClosedAt { get; set; }

    public string Status { get; set; } = "Open";

    public string ChiefComplaint { get; set; } = string.Empty;
    public string HistoryPresentIllness { get; set; } = string.Empty;

    public string SoapSubjective { get; set; } = string.Empty;
    public string SoapObjective { get; set; } = string.Empty;
    public string SoapAssessment { get; set; } = string.Empty;
    public string SoapPlan { get; set; } = string.Empty;

    public List<string> Diagnoses { get; set; } = new();
    public List<string> Prescriptions { get; set; } = new();

    public List<string> Attachments { get; set; } = new();
    public List<string> ConsentReferences { get; set; } = new();

    public List<string> ClinicalNotes { get; set; } = new();

    public string DigitalSignature { get; set; } = string.Empty;

    // Simple audit trail as JSON lines or references to AuditLog entries
    public string AuditTrail { get; set; } = string.Empty;

    public bool IsSigned { get; private set; }
    public Guid? SignedBy { get; private set; }
    public DateTime? SignedAt { get; private set; }
    public string SignatureHash { get; private set; } = string.Empty;

    // Status constants (stored as string in DB)
    public static class Statuses
    {
        public const string Draft = "Draft";
        public const string InProgress = "InProgress";
        public const string Completed = "Completed";
        public const string Signed = "Signed";
        public const string Archived = "Archived";
    }

    public void OpenEncounter()
    {
        if (Status == Statuses.Signed || Status == Statuses.Archived)
            throw new InvalidOperationException("Cannot open an encounter that is signed or archived.");

        Status = Statuses.InProgress;
        UpdatedAt = DateTime.UtcNow;
    }

    public void CloseEncounter()
    {
        if (Status == Statuses.Signed || Status == Statuses.Archived)
            throw new InvalidOperationException("Cannot close an encounter that is signed or archived.");

        ClosedAt = DateTime.UtcNow;
        Status = Statuses.Completed;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddDiagnosis(string diagnosis)
    {
        if (string.IsNullOrWhiteSpace(diagnosis)) throw new ArgumentNullException(nameof(diagnosis));
        if (Status == Statuses.Signed || Status == Statuses.Archived || IsSigned)
            throw new InvalidOperationException("Cannot add diagnosis to a signed or archived encounter.");

        Diagnoses.Add(diagnosis);
        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveDiagnosis(string diagnosis)
    {
        if (string.IsNullOrWhiteSpace(diagnosis)) throw new ArgumentNullException(nameof(diagnosis));
        if (IsSigned || Status == Statuses.Signed || Status == Statuses.Archived)
            throw new InvalidOperationException("Cannot remove diagnosis from a signed or archived encounter.");

        Diagnoses.Remove(diagnosis);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddPrescription(string prescription)
    {
        if (string.IsNullOrWhiteSpace(prescription)) throw new ArgumentNullException(nameof(prescription));
        if (IsSigned || Status == Statuses.Signed || Status == Statuses.Archived)
            throw new InvalidOperationException("Cannot add prescription to a signed or archived encounter.");

        Prescriptions.Add(prescription);
        UpdatedAt = DateTime.UtcNow;
    }

    public void RemovePrescription(string prescription)
    {
        if (string.IsNullOrWhiteSpace(prescription)) throw new ArgumentNullException(nameof(prescription));
        if (IsSigned || Status == Statuses.Signed || Status == Statuses.Archived)
            throw new InvalidOperationException("Cannot remove prescription from a signed or archived encounter.");

        Prescriptions.Remove(prescription);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AttachDocument(string documentReference)
    {
        if (string.IsNullOrWhiteSpace(documentReference)) throw new ArgumentNullException(nameof(documentReference));
        if (IsSigned || Status == Statuses.Signed || Status == Statuses.Archived)
            throw new InvalidOperationException("Cannot attach documents to a signed or archived encounter.");

        Attachments.Add(documentReference);
        UpdatedAt = DateTime.UtcNow;
    }

    public void DetachDocument(string documentReference)
    {
        if (string.IsNullOrWhiteSpace(documentReference)) throw new ArgumentNullException(nameof(documentReference));
        if (IsSigned || Status == Statuses.Signed || Status == Statuses.Archived)
            throw new InvalidOperationException("Cannot detach documents from a signed or archived encounter.");

        Attachments.Remove(documentReference);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddClinicalNote(string note)
    {
        if (string.IsNullOrWhiteSpace(note)) throw new ArgumentNullException(nameof(note));
        if (IsSigned || Status == Statuses.Signed || Status == Statuses.Archived)
            throw new InvalidOperationException("Cannot add clinical notes to a signed or archived encounter.");

        ClinicalNotes.Add(note);
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateSoap(string subjective, string objective, string assessment, string plan)
    {
        if (IsSigned || Status == Statuses.Signed || Status == Statuses.Archived)
            throw new InvalidOperationException("Cannot update SOAP on a signed or archived encounter.");

        SoapSubjective = subjective ?? string.Empty;
        SoapObjective = objective ?? string.Empty;
        SoapAssessment = assessment ?? string.Empty;
        SoapPlan = plan ?? string.Empty;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SignEncounter(Guid userId)
    {
        if (IsSigned) throw new InvalidOperationException("Encounter is already signed.");
        if (Status == Statuses.Archived) throw new InvalidOperationException("Cannot sign an archived encounter.");

        // Generate a lightweight signature hash of relevant content
        var payload = string.Join("|",
            Id.ToString(), PatientId.ToString(), ProviderId.ToString(), string.Join(",", Diagnoses), string.Join(",", Prescriptions), SoapSubjective, SoapObjective, SoapAssessment, SoapPlan);
        using var sha = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(payload);
        var hash = sha.ComputeHash(bytes);
        SignatureHash = Convert.ToHexString(hash);

        IsSigned = true;
        SignedBy = userId;
        SignedAt = DateTime.UtcNow;
        Status = Statuses.Signed;
        UpdatedAt = DateTime.UtcNow;
    }

    public void InvalidateSignature(Guid userId)
    {
        if (!IsSigned) throw new InvalidOperationException("Encounter is not signed.");

        // Invalidate signature and allow editing
        IsSigned = false;
        SignedBy = null;
        SignedAt = null;
        SignatureHash = string.Empty;
        Status = Statuses.InProgress;
        UpdatedAt = DateTime.UtcNow;
    }
}
