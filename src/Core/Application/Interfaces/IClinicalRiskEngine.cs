using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IClinicalRiskEngine
{
    Task<PatientRiskAssessment> AssessPatientRiskAsync(Guid patientId);
    Task<string> CalculateCardiovascularRiskAsync(Guid patientId);
    Task<string> CalculateMetabolicRiskAsync(Guid patientId);
    Task<string> CalculateAbandonmentRiskAsync(Guid patientId);
    Task<string> CalculateSurgicalRiskAsync(Guid patientId);
    Task SaveRiskScoreAsync(Guid patientId, string riskType, string riskLevel, decimal score, Dictionary<string, object> factors);
}
