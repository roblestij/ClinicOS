namespace OS.Domain.Entities;

public class PatientRiskAssessment
{
    public Guid PatientId { get; set; }
    public string CardiovascularRisk { get; set; } = "LOW";
    public string MetabolicRisk { get; set; } = "LOW";
    public string AbandonmentRisk { get; set; } = "LOW";
    public string SurgicalRisk { get; set; } = "LOW";
    public DateTime AssessedAt { get; set; } = DateTime.UtcNow;
    public Dictionary<string, object> RiskFactors { get; set; } = new();
}
