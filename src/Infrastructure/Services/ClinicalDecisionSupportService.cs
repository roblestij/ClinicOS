using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OS.Infrastructure.Services;

public class ClinicalDecisionSupportService :
    IClinicalAlertService,
    IClinicalRuleService,
    IPreventiveFollowUpService,
    IClinicalDashboardService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IAuditService _auditService;
    private readonly IPatientChartService _patientChartService;

    public ClinicalDecisionSupportService(
        ClinicDbContext dbContext,
        IAuditService auditService,
        IPatientChartService patientChartService)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        _patientChartService = patientChartService ?? throw new ArgumentNullException(nameof(patientChartService));
    }

    public async Task<ClinicalAlert> CreateAlertAsync(ClinicalAlert alert, Guid createdBy)
    {
        if (alert == null)
            throw new ArgumentNullException(nameof(alert));

        alert.Status = string.IsNullOrWhiteSpace(alert.Status) ? "Pending" : alert.Status;
        alert.CreatedBy = createdBy;
        alert.CreatedAt = alert.CreatedAt == default ? DateTime.UtcNow : alert.CreatedAt;

        _dbContext.Set<ClinicalAlert>().Add(alert);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "CLINICAL_ALERT",
            "ALERT_CREATED",
            $"Clinical alert created for patient {alert.PatientId}: {alert.AlertType}",
            createdBy.ToString());

        return alert;
    }

    public async Task<IEnumerable<ClinicalAlert>> GetAlertsByPatientAsync(Guid patientId)
    {
        return await _dbContext.Set<ClinicalAlert>()
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<ClinicalAlert>> GetActiveAlertsAsync()
    {
        return await _dbContext.Set<ClinicalAlert>()
            .Where(a => a.Status == "Pending" || a.Status == "Active")
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<ClinicalAlert?> GetAlertByIdAsync(Guid alertId)
    {
        return await _dbContext.Set<ClinicalAlert>().FindAsync(alertId);
    }

    public async Task<IEnumerable<ClinicalRule>> GetActiveRulesAsync()
    {
        return await _dbContext.Set<ClinicalRule>()
            .Include(r => r.Conditions)
            .Include(r => r.Actions)
            .Where(r => r.IsActive)
            .ToListAsync();
    }

    public async Task<ClinicalRule> CreateRuleAsync(ClinicalRule rule)
    {
        if (rule == null)
            throw new ArgumentNullException(nameof(rule));

        _dbContext.Set<ClinicalRule>().Add(rule);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "CLINICAL_RULE",
            "RULE_CREATED",
            $"Clinical rule created: {rule.Name}",
            null);

        return rule;
    }

    public async Task<IEnumerable<ClinicalAlert>> EvaluateRulesAsync(Guid patientId, Guid performedBy)
    {
        var chart = await _patientChartService.BuildPatientChartAsync(patientId);
        var rules = await GetActiveRulesAsync();
        var generatedAlerts = new List<ClinicalAlert>();

        foreach (var rule in rules)
        {
            if (!EvaluateRule(rule, chart))
                continue;

            foreach (var action in rule.Actions)
            {
                if (action == null)
                    continue;

                if (string.Equals(action.ActionType, "CreateAlert", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(action.ActionType, "NotifyProvider", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(action.ActionType, "ScheduleFollowUp", StringComparison.OrdinalIgnoreCase))
                {
                    var alert = new ClinicalAlert
                    {
                        PatientId = patientId,
                        AlertType = string.IsNullOrWhiteSpace(action.ActionType) ? ClinicalAlertType.HighRiskPatient.Name : action.ActionType,
                        RuleId = rule.Id,
                        Message = string.IsNullOrWhiteSpace(action.Description)
                            ? rule.Description
                            : action.Description,
                        Result = action.Payload,
                        Status = "Pending"
                    };

                    generatedAlerts.Add(await CreateAlertAsync(alert, performedBy));
                }
            }
        }

        return generatedAlerts;
    }

    public async Task<IEnumerable<ClinicalAlert>> GeneratePreventiveFollowUpAlertsAsync(Guid patientId, Guid performedBy)
    {
        var chart = await _patientChartService.BuildPatientChartAsync(patientId);
        var followUps = new List<ClinicalAlert>();

        if (!chart.Immunizations.Any())
        {
            followUps.Add(new ClinicalAlert
            {
                PatientId = patientId,
                AlertType = ClinicalAlertType.PreventiveFollowUp.Name,
                Message = "Patient has no recorded immunizations. Review preventive immunization schedule.",
                Result = "ImmunizationReview",
                Status = "Pending"
            });
        }

        if (chart.ChronicConditions.Any() && !chart.Encounters.Any(e => e.CreatedAt >= DateTime.UtcNow.AddMonths(-6)))
        {
            followUps.Add(new ClinicalAlert
            {
                PatientId = patientId,
                AlertType = ClinicalAlertType.PreventiveFollowUp.Name,
                Message = "Patient with chronic condition has no encounter in the last 6 months. Schedule follow-up.",
                Result = "ChronicConditionFollowUp",
                Status = "Pending"
            });
        }

        if (chart.RiskFactors.Any(f => f.Contains("age", StringComparison.OrdinalIgnoreCase) || f.Contains("high", StringComparison.OrdinalIgnoreCase)))
        {
            followUps.Add(new ClinicalAlert
            {
                PatientId = patientId,
                AlertType = ClinicalAlertType.PreventiveFollowUp.Name,
                Message = "Patient identified as higher risk. Confirm care plan and follow-up timing.",
                Result = "RiskFactorReview",
                Status = "Pending"
            });
        }

        foreach (var followUp in followUps)
        {
            await CreateAlertAsync(followUp, performedBy);
        }

        return followUps;
    }

    public async Task<IEnumerable<ClinicalAlert>> GetPendingFollowUpsAsync()
    {
        return await _dbContext.Set<ClinicalAlert>()
            .Where(a => a.AlertType == ClinicalAlertType.PreventiveFollowUp.Name && a.Status == "Pending")
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<ClinicalDashboardSummary> GetDashboardSummaryAsync()
    {
        var activeAlertsCount = await _dbContext.Set<ClinicalAlert>()
            .CountAsync(a => a.Status == "Pending" || a.Status == "Active");

        var pendingFollowUpsCount = await _dbContext.Set<ClinicalAlert>()
            .CountAsync(a => a.AlertType == ClinicalAlertType.PreventiveFollowUp.Name && a.Status == "Pending");

        var highRiskPatientCount = await _dbContext.Set<ClinicalAlert>()
            .CountAsync(a => a.AlertType == ClinicalAlertType.HighRiskPatient.Name && (a.Status == "Pending" || a.Status == "Viewed" || a.Status == "Active"));

        var rulesConfigured = await _dbContext.Set<ClinicalRule>().CountAsync();
        var patientsWithoutControlCount = await GetPatientsWithoutControlCountAsync();

        return new ClinicalDashboardSummary
        {
            ActiveAlerts = activeAlertsCount,
            PendingFollowUps = pendingFollowUpsCount,
            HighRiskPatients = highRiskPatientCount,
            PatientsWithoutControl = patientsWithoutControlCount,
            RulesConfigured = rulesConfigured
        };
    }

    public async Task<int> GetPatientsWithoutControlCountAsync()
    {
        var chronicKeywords = new[] { "diabetes", "hypertension", "hypertensive", "asthma", "copd", "chronic" };
        var sixMonthsAgo = DateTime.UtcNow.AddMonths(-6);

        var chronicPatientIds = await _dbContext.MedicalRecords
            .Where(m => !string.IsNullOrWhiteSpace(m.Diagnosis) && chronicKeywords.Any(k => m.Diagnosis.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
            .Select(m => m.PatientId)
            .Distinct()
            .ToListAsync();

        if (!chronicPatientIds.Any())
            return 0;

        var controlledPatientIds = await _dbContext.ClinicalEncounters
            .Where(e => chronicPatientIds.Contains(e.PatientId) && e.CreatedAt >= sixMonthsAgo)
            .Select(e => e.PatientId)
            .Distinct()
            .ToListAsync();

        return chronicPatientIds.Except(controlledPatientIds).Count();
    }

    public async Task<IEnumerable<ClinicalAlert>> GetRecentAlertsAsync(int maxResults = 20)
    {
        return await _dbContext.Set<ClinicalAlert>()
            .OrderByDescending(a => a.CreatedAt)
            .Take(maxResults)
            .ToListAsync();
    }

    public async Task MarkAlertViewedAsync(Guid alertId, Guid viewedBy)
    {
        var alert = await GetAlertByIdAsync(alertId);
        if (alert == null)
            return;

        alert.Status = "Viewed";
        alert.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "CLINICAL_ALERT",
            "ALERT_VIEWED",
            $"Clinical alert viewed: {alert.Id}",
            viewedBy.ToString());
    }

    public async Task ResolveAlertAsync(Guid alertId, Guid resolvedBy)
    {
        var alert = await GetAlertByIdAsync(alertId);
        if (alert == null)
            return;

        alert.Status = "Resolved";
        alert.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "CLINICAL_ALERT",
            "ALERT_RESOLVED",
            $"Clinical alert resolved: {alert.Id}",
            resolvedBy.ToString());
    }

    public async Task IgnoreAlertAsync(Guid alertId, Guid ignoredBy, string reason)
    {
        var alert = await GetAlertByIdAsync(alertId);
        if (alert == null)
            return;

        alert.Status = "Ignored";
        alert.Result = reason;
        alert.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "CLINICAL_ALERT",
            "ALERT_IGNORED",
            $"Clinical alert ignored: {alert.Id}. Reason: {reason}",
            ignoredBy.ToString());
    }

    public async Task<IEnumerable<ClinicalRule>> GetRuleHealthSummaryAsync()
    {
        return await _dbContext.Set<ClinicalRule>()
            .Include(r => r.Conditions)
            .Include(r => r.Actions)
            .ToListAsync();
    }

    private static bool EvaluateRule(ClinicalRule rule, PatientChart chart)
    {
        if (rule == null || rule.Conditions == null || !rule.Conditions.Any())
            return false;

        foreach (var condition in rule.Conditions)
        {
            if (!EvaluateCondition(condition, chart))
                return false;
        }

        return true;
    }

    private static bool EvaluateCondition(ClinicalRuleCondition condition, PatientChart chart)
    {
        if (condition == null || chart == null)
            return false;

        var value = condition.Value?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(condition.ConditionType))
            return false;

        return condition.ConditionType switch
        {
            "HasAllergy" => chart.Allergies.Any(a => a.Substance.Contains(value, StringComparison.OrdinalIgnoreCase) || a.Reaction.Contains(value, StringComparison.OrdinalIgnoreCase) || a.Severity.Contains(value, StringComparison.OrdinalIgnoreCase)),
            "HasChronicCondition" => chart.ChronicConditions.Any(c => c.Diagnosis.Contains(value, StringComparison.OrdinalIgnoreCase)),
            "HasActiveProblem" => chart.ActiveProblems.Any(p => p.Problem.Contains(value, StringComparison.OrdinalIgnoreCase)),
            "ActiveMedication" => chart.ActiveMedications.Any(m => m.Medication.Contains(value, StringComparison.OrdinalIgnoreCase)),
            "RiskFactor" => chart.RiskFactors.Any(r => r.Contains(value, StringComparison.OrdinalIgnoreCase)),
            "FamilyHistory" => chart.FamilyHistory.Any(f => f.Condition.Contains(value, StringComparison.OrdinalIgnoreCase) || f.Relationship.Contains(value, StringComparison.OrdinalIgnoreCase)),
            "ImmunizationMissing" => !chart.Immunizations.Any(i => i.Vaccine.Contains(value, StringComparison.OrdinalIgnoreCase)),
            "PatientAgeGreaterThan" => GetPatientAge(chart.Patient) > ParseInt(value),
            "PatientAgeLessThan" => GetPatientAge(chart.Patient) < ParseInt(value),
            _ => false,
        };
    }

    private static int ParseInt(string value)
    {
        return int.TryParse(value, out var parsed) ? parsed : 0;
    }

    private static int GetPatientAge(Patient? patient)
    {
        if (patient == null) return 0;

        var now = DateTime.UtcNow;
        var age = now.Year - patient.DateOfBirth.Year;
        if (patient.DateOfBirth.Date > now.AddYears(-age))
        {
            age--;
        }

        return age;
    }
}
