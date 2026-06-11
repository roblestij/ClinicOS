using System;
using System.Collections.Generic;
using OS.Domain.Common;

namespace OS.Domain.Entities;

public class PatientChart : AggregateRoot
{
    public Guid PatientId { get; set; }

    public Patient? Patient { get; set; }

    public IList<ClinicalEncounter> Encounters { get; set; } = new List<ClinicalEncounter>();

    public IList<string> Diagnoses { get; set; } = new List<string>();

    public IList<string> Prescriptions { get; set; } = new List<string>();

    public IList<PatientAllergy> Allergies { get; set; } = new List<PatientAllergy>();

    public IList<PatientChronicCondition> ChronicConditions { get; set; } = new List<PatientChronicCondition>();

    public IList<PatientActiveProblem> ActiveProblems { get; set; } = new List<PatientActiveProblem>();

    public IList<PatientActiveMedication> ActiveMedications { get; set; } = new List<PatientActiveMedication>();

    public IList<PatientFamilyHistory> FamilyHistory { get; set; } = new List<PatientFamilyHistory>();

    public IList<PatientImmunization> Immunizations { get; set; } = new List<PatientImmunization>();

    public IList<Surgery> SurgicalProcedures { get; set; } = new List<Surgery>();

    public IList<string> RiskFactors { get; set; } = new List<string>();

    public IList<TimelineEvent> Timeline { get; set; } = new List<TimelineEvent>();

    public ClinicalSummary Summary { get; set; } = new ClinicalSummary();
}

public class TimelineEvent
{
    public DateTime OccurredAt { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class ClinicalSummary
{
    public IList<string> ActiveProblems { get; set; } = new List<string>();
    public IList<string> Allergies { get; set; } = new List<string>();
    public IList<string> ActiveMedications { get; set; } = new List<string>();
    public IList<ClinicalEncounter> RecentEncounters { get; set; } = new List<ClinicalEncounter>();
    public IList<string> RiskFactors { get; set; } = new List<string>();
}
