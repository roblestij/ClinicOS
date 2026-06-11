using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OS.Infrastructure.Services;

public class PatientChartService : IPatientChartService
{
    private readonly ClinicDbContext _db;

    public PatientChartService(ClinicDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public async Task<PatientChart> GetPatientChartAsync(Guid patientId)
    {
        // alias to build for compatibility
        return await BuildPatientChartAsync(patientId);
    }

    public async Task<PatientChart> BuildPatientChartAsync(Guid patientId)
    {
        var chart = new PatientChart { PatientId = patientId };

        var patient = await _db.Patients.FindAsync(patientId);
        if (patient == null) throw new InvalidOperationException("Patient not found");
        chart.Patient = patient;

        var encounters = await _db.ClinicalEncounters.Where(e => e.PatientId == patientId).ToListAsync();
        chart.Encounters = encounters;

        // Consolidate diagnoses and prescriptions
        chart.Diagnoses = encounters.SelectMany(e => e.Diagnoses).Distinct().ToList();
        chart.Prescriptions = encounters.SelectMany(e => e.Prescriptions).Distinct().ToList();

        // Surgical procedures from schedules and linked procedures
        var schedules = await _db.SurgerySchedules.Where(s => s.PatientId == patientId).ToListAsync();
        var procedureIds = await _db.SurgeryScheduleProcedures.Where(p => schedules.Select(s => s.Id).Contains(p.SurgeryScheduleId)).Select(p => p.SurgeryId).Distinct().ToListAsync();
        chart.SurgicalProcedures = await _db.Surgeries.Where(s => procedureIds.Contains(s.Id)).ToListAsync();

        // Allergies and chronic conditions inferred from medical records
        var medRecs = await _db.MedicalRecords.Where(m => m.PatientId == patientId).ToListAsync();
        var allergyTexts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var chronicTexts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var chronicKeywords = new[] { "diabetes", "hypertension", "hypertensive", "asthma", "copd", "chronic" };

        foreach (var mr in medRecs)
        {
            if (!string.IsNullOrWhiteSpace(mr.Diagnosis) && chronicKeywords.Any(k => mr.Diagnosis.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
                chronicTexts.Add(mr.Diagnosis);

            if (!string.IsNullOrWhiteSpace(mr.Notes) && mr.Notes.IndexOf("allerg", StringComparison.OrdinalIgnoreCase) >= 0)
                allergyTexts.Add(mr.Notes);

            if (!string.IsNullOrWhiteSpace(mr.Diagnosis) && mr.Diagnosis.IndexOf("allerg", StringComparison.OrdinalIgnoreCase) >= 0)
                allergyTexts.Add(mr.Diagnosis);
        }

        // also check patient notes for allergies
        if (!string.IsNullOrWhiteSpace(patient.Notes) && patient.Notes.IndexOf("allerg", StringComparison.OrdinalIgnoreCase) >= 0)
            allergyTexts.Add(patient.Notes);

        chart.Allergies = allergyTexts
            .Select(a => new PatientAllergy
            {
                PatientId = patientId,
                Substance = a,
                Reaction = "Unknown",
                Severity = "Unknown"
            })
            .ToList();

        chart.ChronicConditions = chronicTexts
            .Select(c => new PatientChronicCondition
            {
                PatientId = patientId,
                Diagnosis = c,
                Status = "Active"
            })
            .ToList();

        chart.ActiveProblems = encounters
            .SelectMany(e => e.Diagnoses)
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(d => new PatientActiveProblem
            {
                PatientId = patientId,
                Problem = d,
                Status = "Active"
            })
            .ToList();

        chart.ActiveMedications = encounters
            .SelectMany(e => e.Prescriptions)
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(p => new PatientActiveMedication
            {
                PatientId = patientId,
                Medication = p,
                Dose = "Unknown",
                Frequency = "Unknown"
            })
            .ToList();

        chart.FamilyHistory = medRecs
            .Where(m => !string.IsNullOrWhiteSpace(m.Notes) && m.Notes.IndexOf("family", StringComparison.OrdinalIgnoreCase) >= 0)
            .Select(m => new PatientFamilyHistory
            {
                PatientId = patientId,
                Condition = m.Diagnosis ?? "Family history",
                Relationship = "Unknown",
                Notes = m.Notes ?? string.Empty
            })
            .ToList();

        chart.Immunizations = medRecs
            .Where(m => !string.IsNullOrWhiteSpace(m.Notes) && m.Notes.IndexOf("vaccine", StringComparison.OrdinalIgnoreCase) >= 0)
            .Select(m => new PatientImmunization
            {
                PatientId = patientId,
                Vaccine = m.Diagnosis ?? "Unknown",
                Date = m.CreatedAt,
                Lot = "Unknown",
                Provider = "Unknown"
            })
            .ToList();

        chart.RiskFactors = new List<string>();

        // Timeline: combine encounters, medical records, surgeries
        var timeline = new List<TimelineEvent>();
        timeline.AddRange(encounters.Select(e => new TimelineEvent { OccurredAt = e.CreatedAt, EventType = "Encounter", Description = e.ChiefComplaint }));
        timeline.AddRange(medRecs.Select(m => new TimelineEvent { OccurredAt = m.CreatedAt, EventType = "MedicalRecord", Description = m.Diagnosis }));
        timeline.AddRange(schedules.Select(s => new TimelineEvent { OccurredAt = s.ScheduledDateTime, EventType = "SurgerySchedule", Description = s.OperatingRoomNumber }));

        var labOrders = await _db.LabOrders.Where(o => o.PatientId == patientId).ToListAsync();
        timeline.AddRange(labOrders.Select(o => new TimelineEvent { OccurredAt = o.RequestDate, EventType = "Laboratorio", Description = o.ClinicalDiagnosis ?? o.Status }));
        var labResults = await _db.LabResults.Where(r => labOrders.Select(o => o.Id).Contains(r.LabOrderId)).ToListAsync();
        timeline.AddRange(labResults.Select(r => new TimelineEvent { OccurredAt = r.AnalysisDate, EventType = "ResultadoLab", Description = $"{r.ParameterName}: {r.Value}" }));

        var imagingOrders = await _db.ImagingOrders.Where(o => o.PatientId == patientId).ToListAsync();
        timeline.AddRange(imagingOrders.Select(o => new TimelineEvent { OccurredAt = o.RequestDate, EventType = "Estudio", Description = o.ClinicalIndication ?? o.Status }));

        timeline = timeline.OrderByDescending(t => t.OccurredAt).ToList();
        chart.Timeline = timeline;

        // Summary: active problems from chronic conditions and recent diagnoses
        chart.Summary.ActiveProblems = chart.ChronicConditions.Select(c => c.Diagnosis)
            .Concat(chart.Diagnoses.Take(5))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        chart.Summary.Allergies = chart.Allergies.Select(a => a.Substance).ToList();
        chart.Summary.ActiveMedications = chart.Prescriptions.Take(10).ToList();
        chart.Summary.RecentEncounters = chart.Encounters.OrderByDescending(e => e.CreatedAt).Take(5).ToList();

        // Risk factors simple heuristic: age and chronic conditions
        var age = DateTime.UtcNow.Year - patient.DateOfBirth.Year;
        if (patient.DateOfBirth.Date > DateTime.UtcNow.AddYears(-age)) age--;
        if (age >= 65) chart.Summary.RiskFactors.Add("Advanced age");
        if (chart.ChronicConditions.Any())
        {
            foreach (var c in chart.ChronicConditions)
            {
                if (!chart.Summary.RiskFactors.Contains(c.Diagnosis, StringComparer.OrdinalIgnoreCase))
                    chart.Summary.RiskFactors.Add(c.Diagnosis);
            }
        }

        return chart;
    }
}
