using OS.Application.Interfaces;
using OS.Domain.Entities;
using System.Text.Json;

namespace OS.Infrastructure.Services;

public class ClinicalRiskEngine : IClinicalRiskEngine
{
    private readonly IRepository<Patient> _patientRepository;
    private readonly IRepository<ClinicalRiskScore> _riskScoreRepository;
    private readonly IRepository<ClinicalEncounter> _encounterRepository;
    private readonly IRepository<PatientChronicCondition> _chronicConditionRepository;
    private readonly IRepository<PatientActiveProblem> _activeProblemRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ClinicalRiskEngine(
        IRepository<Patient> patientRepository,
        IRepository<ClinicalRiskScore> riskScoreRepository,
        IRepository<ClinicalEncounter> encounterRepository,
        IRepository<PatientChronicCondition> chronicConditionRepository,
        IRepository<PatientActiveProblem> activeProblemRepository,
        IUnitOfWork unitOfWork)
    {
        _patientRepository = patientRepository;
        _riskScoreRepository = riskScoreRepository;
        _encounterRepository = encounterRepository;
        _chronicConditionRepository = chronicConditionRepository;
        _activeProblemRepository = activeProblemRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PatientRiskAssessment> AssessPatientRiskAsync(Guid patientId)
    {
        var assessment = new PatientRiskAssessment
        {
            PatientId = patientId,
            CardiovascularRisk = await CalculateCardiovascularRiskAsync(patientId),
            MetabolicRisk = await CalculateMetabolicRiskAsync(patientId),
            AbandonmentRisk = await CalculateAbandonmentRiskAsync(patientId),
            SurgicalRisk = await CalculateSurgicalRiskAsync(patientId),
            AssessedAt = DateTime.UtcNow
        };

        return assessment;
    }

    public async Task<string> CalculateCardiovascularRiskAsync(Guid patientId)
    {
        var patient = await _patientRepository.GetByIdAsync(patientId);
        if (patient == null) return "LOW";

        var factors = new Dictionary<string, object>();
        decimal riskScore = 0;

        // Age factor
        var age = CalculateAge(patient.DateOfBirth);
        if (age >= 65) riskScore += 30;
        else if (age >= 55) riskScore += 20;
        else if (age >= 45) riskScore += 10;
        factors["Age"] = age;

        // Sex factor
        factors["Gender"] = patient.Gender?.ToString() ?? "Unknown";
        if (patient.Gender == OS.Domain.Enums.Gender.Male) riskScore += 10;

        // Hypertension (check from chronic conditions)
        var hasHypertension = await HasChronicConditionAsync(patientId, "Hypertension");
        if (hasHypertension) riskScore += 25;
        factors["Hypertension"] = hasHypertension;

        // Diabetes
        var hasDiabetes = await HasChronicConditionAsync(patientId, "Diabetes");
        if (hasDiabetes) riskScore += 25;
        factors["Diabetes"] = hasDiabetes;

        // Smoking (check from active problems)
        var isSmoker = await HasActiveProblemAsync(patientId, "Smoking");
        if (isSmoker) riskScore += 20;
        factors["Smoking"] = isSmoker;

        // BMI
        var bmi = await CalculateBMIAsync(patientId);
        if (bmi >= 30) riskScore += 15;
        else if (bmi >= 25) riskScore += 10;
        factors["BMI"] = bmi;

        var riskLevel = riskScore >= 70 ? "HIGH" : riskScore >= 40 ? "MEDIUM" : "LOW";
        await SaveRiskScoreAsync(patientId, "Cardiovascular", riskLevel, riskScore, factors);

        return riskLevel;
    }

    public async Task<string> CalculateMetabolicRiskAsync(Guid patientId)
    {
        var factors = new Dictionary<string, object>();
        decimal riskScore = 0;

        // BMI
        var bmi = await CalculateBMIAsync(patientId);
        if (bmi >= 35) riskScore += 40;
        else if (bmi >= 30) riskScore += 30;
        else if (bmi >= 25) riskScore += 20;
        factors["BMI"] = bmi;

        // Diabetes
        var hasDiabetes = await HasChronicConditionAsync(patientId, "Diabetes");
        if (hasDiabetes) riskScore += 35;
        factors["Diabetes"] = hasDiabetes;

        // Dyslipidemia
        var hasDyslipidemia = await HasChronicConditionAsync(patientId, "Dyslipidemia");
        if (hasDyslipidemia) riskScore += 25;
        factors["Dyslipidemia"] = hasDyslipidemia;

        var riskLevel = riskScore >= 70 ? "HIGH" : riskScore >= 40 ? "MEDIUM" : "LOW";
        await SaveRiskScoreAsync(patientId, "Metabolic", riskLevel, riskScore, factors);

        return riskLevel;
    }

    public async Task<string> CalculateAbandonmentRiskAsync(Guid patientId)
    {
        var factors = new Dictionary<string, object>();
        decimal riskScore = 0;

        // Missed appointments in last 6 months
        var encounters = await _encounterRepository.FindAsync(e => e.PatientId == patientId);
        var recentEncounters = encounters.Where(e => e.CreatedAt >= DateTime.Now.AddMonths(-6)).ToList();
        var missedCount = recentEncounters.Count(e => e.Status == "Cancelled" || e.Status == "NoShow");
        
        if (missedCount >= 3) riskScore += 40;
        else if (missedCount >= 2) riskScore += 25;
        else if (missedCount >= 1) riskScore += 10;
        factors["MissedAppointments"] = missedCount;

        // Lack of follow-up (no encounter in last 3 months for chronic patients)
        var hasChronic = await HasChronicConditionAsync(patientId, "Diabetes") || 
                         await HasChronicConditionAsync(patientId, "Hypertension");
        if (hasChronic)
        {
            var lastEncounter = recentEncounters.OrderByDescending(e => e.CreatedAt).FirstOrDefault();
            if (lastEncounter == null || lastEncounter.CreatedAt < DateTime.Now.AddMonths(-3))
            {
                riskScore += 30;
                factors["NoFollowUp"] = true;
            }
        }

        // Overdue controls (simplified - check for overdue preventive care)
        factors["OverdueControls"] = false;

        var riskLevel = riskScore >= 60 ? "HIGH" : riskScore >= 30 ? "MEDIUM" : "LOW";
        await SaveRiskScoreAsync(patientId, "Abandonment", riskLevel, riskScore, factors);

        return riskLevel;
    }

    public async Task<string> CalculateSurgicalRiskAsync(Guid patientId)
    {
        var patient = await _patientRepository.GetByIdAsync(patientId);
        if (patient == null) return "LOW";

        var factors = new Dictionary<string, object>();
        decimal riskScore = 0;

        // Age
        var age = CalculateAge(patient.DateOfBirth);
        if (age >= 75) riskScore += 30;
        else if (age >= 65) riskScore += 20;
        else if (age >= 55) riskScore += 10;
        factors["Age"] = age;

        // Comorbidities
        var comorbidityCount = 0;
        if (await HasChronicConditionAsync(patientId, "Diabetes")) comorbidityCount++;
        if (await HasChronicConditionAsync(patientId, "Hypertension")) comorbidityCount++;
        if (await HasChronicConditionAsync(patientId, "HeartDisease")) comorbidityCount++;
        if (await HasChronicConditionAsync(patientId, "KidneyDisease")) comorbidityCount++;

        riskScore += comorbidityCount * 15;
        factors["Comorbidities"] = comorbidityCount;

        // Previous procedures (simplified)
        factors["PreviousProcedures"] = 0;

        // Previous surgical events (simplified)
        factors["SurgicalEvents"] = 0;

        var riskLevel = riskScore >= 60 ? "HIGH" : riskScore >= 30 ? "MEDIUM" : "LOW";
        await SaveRiskScoreAsync(patientId, "Surgical", riskLevel, riskScore, factors);

        return riskLevel;
    }

    public async Task SaveRiskScoreAsync(Guid patientId, string riskType, string riskLevel, decimal score, Dictionary<string, object> factors)
    {
        var riskScore = new ClinicalRiskScore
        {
            PatientId = patientId,
            RiskType = riskType,
            RiskLevel = riskLevel,
            Score = score,
            Factors = JsonSerializer.Serialize(factors),
            CalculatedAt = DateTime.UtcNow
        };

        await _riskScoreRepository.AddAsync(riskScore);
        await _unitOfWork.SaveChangesAsync();
    }

    private int CalculateAge(DateTime dateOfBirth)
    {
        var today = DateTime.Today;
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth.Date > today.AddYears(-age)) age--;
        return age;
    }

    private async Task<bool> HasChronicConditionAsync(Guid patientId, string condition)
    {
        var conditions = await _chronicConditionRepository.FindAsync(c => c.PatientId == patientId);
        return conditions.Any(c => c.Diagnosis.Contains(condition, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<bool> HasActiveProblemAsync(Guid patientId, string problem)
    {
        var problems = await _activeProblemRepository.FindAsync(p => p.PatientId == patientId);
        return problems.Any(p => p.Problem.Contains(problem, StringComparison.OrdinalIgnoreCase) && p.Status == "Active");
    }

    private async Task<decimal> CalculateBMIAsync(Guid patientId)
    {
        // BMI calculation requires weight and height data
        // Since Patient doesn't have these properties directly, we'll use a simplified approach
        // In a real implementation, this would query a PatientVitals entity
        var patient = await _patientRepository.GetByIdAsync(patientId);
        if (patient == null) return 0m;

        // For now, return a default BMI of 25 (normal range)
        // This should be replaced with actual vitals data when available
        return 25m;
    }
}
