using OS.Domain.Common;
using System;
using System.Collections.Generic;

namespace OS.Domain.Entities;

public class PatientAllergy : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string Substance { get; set; } = string.Empty;
    public string Reaction { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public Guid RecordedBy { get; set; }
    public Patient? Patient { get; set; }
}

public class PatientChronicCondition : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? OnsetDate { get; set; }
    public Patient? Patient { get; set; }
}

public class PatientActiveProblem : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string Problem { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public Patient? Patient { get; set; }
}

public class PatientActiveMedication : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string Medication { get; set; } = string.Empty;
    public string Dose { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Patient? Patient { get; set; }
}

public class PatientFamilyHistory : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string Condition { get; set; } = string.Empty;
    public string Relationship { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public Patient? Patient { get; set; }
}

public class PatientImmunization : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string Vaccine { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Lot { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public Patient? Patient { get; set; }
}

public class ClinicalAlert : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string AlertType { get; set; } = string.Empty;
    public Guid? RuleId { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string Result { get; set; } = string.Empty;
    public string? AdditionalData { get; set; }
    public DateTime? ViewedAt { get; set; }
    public Guid? ViewedBy { get; set; }
}

public class ClinicalAlertType
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public static ClinicalAlertType AllergyAlert => new() { Name = "AllergyAlert", Description = "Alert when medication matches a known patient allergy." };
    public static ClinicalAlertType DuplicateMedication => new() { Name = "DuplicateMedicationAlert", Description = "Alert when medication already active for the patient." };
    public static ClinicalAlertType MedicationWarning => new() { Name = "MedicationWarningAlert", Description = "Alert when a prescription triggers allergy or duplication warnings." };
    public static ClinicalAlertType ChronicCondition => new() { Name = "ChronicConditionAlert", Description = "Alert when patient with chronic condition has an active consultation." };
    public static ClinicalAlertType HighRiskPatient => new() { Name = "HighRiskPatientAlert", Description = "Alert when patient risk factors are elevated." };
    public static ClinicalAlertType PediatricAlert => new() { Name = "PediatricAlert", Description = "Alert when patient age is exactly 65 years." };
    public static ClinicalAlertType PreventiveFollowUp => new() { Name = "PreventiveFollowUpAlert", Description = "Alert for preventive follow-up tasks." };
}

public class ClinicalRule : AggregateRoot
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public ICollection<ClinicalRuleCondition> Conditions { get; set; } = new List<ClinicalRuleCondition>();
    public ICollection<ClinicalRuleAction> Actions { get; set; } = new List<ClinicalRuleAction>();
}

public class ClinicalRuleCondition : AggregateRoot
{
    public Guid ClinicalRuleId { get; set; }
    public string ConditionType { get; set; } = string.Empty;
    public string Parameter { get; set; } = string.Empty;
    public string Comparison { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public ClinicalRule? ClinicalRule { get; set; }
}

public class ClinicalRuleAction : AggregateRoot
{
    public Guid ClinicalRuleId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public ClinicalRule? ClinicalRule { get; set; }
}
